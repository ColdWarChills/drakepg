// Pack an original animation into the same row-major 4x4 atlas as the Unity paper effects.
// node scripts/paper_pack.mjs input.mp4 output.png first last [--rgba]
import { spawnSync } from 'node:child_process';
import { existsSync } from 'node:fs';

const [input, output, start, end, mode, ...extra] = process.argv.slice(2);
const first = Number(start), last = Number(end);
if (!input || !output?.toLowerCase().endsWith('.png') || !(Number.isSafeInteger(first) &&
    Number.isSafeInteger(last) && first >= 0 && last-first >= 15) ||
    (mode && mode !== '--rgba') || extra.length) {
  console.error('Use node scripts/paper_pack.mjs input.mp4 output.png first last [--rgba]');
  console.error('Choose at least 16 source frames. Frame numbers start at zero and include both ends.');
  process.exit(1);
}
if (existsSync(output)) throw Error('Choose a new PNG name. This packer keeps earlier versions.');
const side = 512, count = 16, bytes = side * side * 4 * count;
function ffmpeg(args, input) {
  const r = spawnSync('ffmpeg', ['-nostdin', '-v', 'error', ...args], {input, maxBuffer: bytes + 65536});
  if (r.error) throw r.error;
  if (r.status) throw Error(r.stderr.toString() || 'FFmpeg failed');
  return r.stdout;
}
const frames = Array.from({length: count}, (_,i) => Math.round(first + (last-first) * i / 15));
const matte = mode === '--rgba' ? 'black@0' : '0xff00ff';
const select = frames.map(i => 'eq(n,' + i + ')').join('+');
const vf = "select='" + select + "',format=rgba,scale=488:488:force_original_aspect_ratio=decrease," +
           'pad=512:512:(ow-iw)/2:(oh-ih)/2:color=' + matte;
const data = ffmpeg(['-i',input,'-vf',vf,'-fps_mode','passthrough','-frames:v','16','-pix_fmt','rgba','-f','rawvideo','-']);
if (data.length !== bytes) throw Error('Clip too short. Lower the last frame or supply a longer source.');
if (!mode) {
  // Estimate magenta coverage then subtract the matte before storing straight alpha.
  // This is for gold, red and cream paper. Purple or pink art needs real alpha.
  const clamp = n => Math.min(255,Math.max(0,Math.round(n)));
  for (let i=0; i<data.length; i+=4) {
    const bias = Math.min(data[i],data[i+2])-data[i+1];
    const a = 1 - Math.min(1,Math.max(0,(bias-14)/208));
    data[i+3] = clamp(a*255);
    if (a < .01) { data.fill(0,i,i+4); continue; }
    data[i] = clamp((data[i]-255*(1-a))/a);
    data[i+1] = clamp(data[i+1]/a);
    data[i+2] = clamp((data[i+2]-255*(1-a))/a);
  }
}
ffmpeg(['-n','-f','rawvideo','-pixel_format','rgba','-video_size','512x512','-i','-',
        '-vf','tile=4x4','-frames:v','1','-update','1',output],data);
console.log('Packed',frames.join(', '),'into',output);
