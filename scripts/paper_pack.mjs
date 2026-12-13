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
  // Key each frame against its own background, measured in the corners of the picture (a video model
  // returns something like (232,18,226), not pure magenta, and it drifts between frames). Alpha comes from
  // how magenta a pixel is (min(R,B)-G) on a tight ramp, so edges stay crisp; then the measured matte is
  // subtracted and any leftover magenta spill is pulled out of blue. This is for gold, red and cream paper.
  // Purple or pink art needs real alpha (--rgba).
  const clamp = n => Math.min(255,Math.max(0,Math.round(n)));
  const cell = side*side*4, inset = Math.ceil((side-488)/2) + 4, patch = 16;
  const median = a => a.sort((x,y)=>x-y)[a.length>>1];
  for (let f=0; f<count; f++) {
    const o = f*cell, R=[], G=[], B=[];
    for (const [cx,cy] of [[inset,inset],[side-inset-patch,inset],[inset,side-inset-patch],[side-inset-patch,side-inset-patch]])
      for (let y=cy; y<cy+patch; y++) for (let x=cx; x<cx+patch; x++) {
        const i = o + (y*side+x)*4; R.push(data[i]); G.push(data[i+1]); B.push(data[i+2]);
      }
    const m = [median(R), median(G), median(B)];
    const full = Math.min(m[0],m[2]) - m[1];            // the matte's own magenta-ness
    if (full < 120) throw Error('Frame '+frames[f]+' has no magenta background in its corners: '+m);
    const solid = 40, clear = full - 30;                // below solid: paper; above clear: background
    for (let i=o; i<o+cell; i+=4) {
      const bias = Math.min(data[i],data[i+2]) - data[i+1];
      const a = 1 - Math.min(1, Math.max(0, (bias-solid)/(clear-solid)));
      if (a < .06) { data.fill(0,i,i+4); continue; }
      data[i+3] = clamp(a*255);
      for (let c=0; c<3; c++) data[i+c] = clamp((data[i+c]-m[c]*(1-a))/a);
      // Spill: warm paper never has blue above green and red at once.
      if (data[i+2] > data[i+1]) data[i+2] = data[i+1];
    }
  }
}
ffmpeg(['-n','-f','rawvideo','-pixel_format','rgba','-video_size','512x512','-i','-',
        '-vf','tile=4x4','-frames:v','1','-update','1',output],data);
console.log('Packed',frames.join(', '),'into',output);
