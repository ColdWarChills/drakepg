// Build two single-pass ComfyUI workflows from the locally installed LTX 2.5 I2V template.
// `node scripts/paper_ltx.mjs` only writes the UI JSON (for dragging into ComfyUI).
// `node scripts/paper_ltx.mjs run <key on magenta.png> <take name> [--effect hit|slash] [--seed N]
//    [--size 512] [--frames 49] [--strength 1] [--compression 18] [--prompt "motion text"]` queues one take through the
//    HTTP API and saves its frames to art/review/paper_vfx/takes/<take name>/ (needs ComfyUI on :8188).
import { readFileSync, mkdirSync, writeFileSync, existsSync } from 'node:fs';
import { basename } from 'node:path';
import { homedir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { randomUUID } from 'node:crypto';
import assert from 'node:assert/strict';

const poses = {
  hit: 'A tiny ivory spark at centre expands once. Red and gold paper diamonds snap outwards, turn edge-on and scatter. Leave the centre empty as the tips fly off. End on empty magenta.',
  slash: 'One gold paper crescent cuts clockwise. Its broad tip sweeps down the right edge. The thin tail chases the tip, leaving only three small triangular paper chips. End on empty magenta.'
};
const camera = 'Locked front view of a single cut-paper effect. Keep the centre fixed. Crisp flat folds, steady colour. Solid unchanging bright magenta background. One continuous motion with no camera movement.';
const HOST = 'http://127.0.0.1:8188';

if (process.argv[2] === 'run') await runTake(process.argv.slice(3));
else buildWorkflows();

async function runTake(argv) {
  const [keyPath, name, ...rest] = argv;
  const opt = (k, d) => { const i = rest.indexOf('--'+k); return i < 0 ? d : rest[i+1]; };
  assert(keyPath && name && existsSync(keyPath), 'Use: run <key.png> <take name> [--effect hit|slash] [--seed N] ...');
  const effect = opt('effect', name.startsWith('slash') ? 'slash' : 'hit');
  const seed = Number(opt('seed', 1703)), size = Number(opt('size', 512)), frames = Number(opt('frames', 49));
  const strength = Number(opt('strength', 1)), compression = Number(opt('compression', 18));
  assert((frames - 1) % 8 === 0 && size % 32 === 0, 'frames must be 8n+1 and size a multiple of 32');
  const motion = camera + ' ' + opt('prompt', poses[effect]);
  const dir = fileURLToPath(new URL('../art/review/paper_vfx/takes/'+name+'/', import.meta.url));
  assert(!existsSync(dir), 'Take '+name+' exists. Choose a new name.');
  // Upload the key.
  const form = new FormData();
  form.append('image', new Blob([readFileSync(keyPath)], {type:'image/png'}), 'paper_'+name+'_'+basename(keyPath));
  form.append('overwrite', 'true');
  const up = await (await fetch(HOST+'/upload/image', {method:'POST', body:form})).json();
  // The template's first-stage nodes as one 512 pass. Strength 1 (the template's 0.7 belongs to its
  // half-size first stage, which a second pass at strength 1 then corrects; one pass would let frame 0 drift).
  // CFG is 1/1 in this distilled graph, so the negative prompt has no effect.
  const g = {
    1:{class_type:'LoadImage',inputs:{image:up.name}},
    2:{class_type:'CLIPLoader',inputs:{clip_name:'gemma4-12b-with-proj-ltx-2.5-comfy-int8-convrot.safetensors',type:'ltxv',device:'default'}},
    3:{class_type:'UNETLoader',inputs:{unet_name:'ltx-2.5-22b-distilled-transformer-comfy-int8-convrot.safetensors',weight_dtype:'default'}},
    4:{class_type:'VAELoader',inputs:{vae_name:'ltx-2.5-video-vae-bf16.safetensors'}},
    5:{class_type:'VAELoader',inputs:{vae_name:'ltx-2.5-audio-vae-bf16.safetensors'}},
    6:{class_type:'ImageScale',inputs:{image:[1,0],upscale_method:'lanczos',width:size,height:size,crop:'disabled'}},
    7:{class_type:'LTXVPreprocess',inputs:{image:[6,0],img_compression:compression}},
    8:{class_type:'EmptyLTXVLatentVideo',inputs:{width:size,height:size,length:frames,batch_size:1}},
    9:{class_type:'CLIPTextEncode',inputs:{clip:[2,0],text:motion}},
    10:{class_type:'CLIPTextEncode',inputs:{clip:[2,0],text:'scenery, characters, glow, smoke, camera move, text'}},
    11:{class_type:'LTXVEmptyLatentAudio',inputs:{frames_number:frames,frame_rate:24,batch_size:1,audio_vae:[5,0]}},
    12:{class_type:'LTXVImgToVideoInplace',inputs:{vae:[4,0],image:[7,0],latent:[8,0],strength,bypass:false}},
    13:{class_type:'LTXVConditioning',inputs:{positive:[9,0],negative:[10,0],frame_rate:24}},
    14:{class_type:'LTXVConcatAVLatent',inputs:{video_latent:[12,0],audio_latent:[11,0]}},
    15:{class_type:'RandomNoise',inputs:{noise_seed:seed}},
    16:{class_type:'KSamplerSelect',inputs:{sampler_name:'euler_ancestral'}},
    17:{class_type:'ManualSigmas',inputs:{sigmas:'1.0, 0.99375, 0.9875, 0.98125, 0.975, 0.909375, 0.725, 0.421875, 0.0'}},
    18:{class_type:'LTXVDualCFGGuider',inputs:{model:[3,0],positive:[13,0],negative:[13,1],video_cfg:1,audio_cfg:1}},
    19:{class_type:'SamplerCustomAdvanced',inputs:{noise:[15,0],guider:[18,0],sampler:[16,0],sigmas:[17,0],latent_image:[14,0]}},
    20:{class_type:'LTXVSeparateAVLatent',inputs:{av_latent:[19,0]}},
    21:{class_type:'VAEDecodeTiled',inputs:{samples:[20,0],vae:[4,0],tile_size:512,overlap:64,temporal_size:64,temporal_overlap:16}},
    22:{class_type:'SaveImage',inputs:{images:[21,0],filename_prefix:'paper_vfx/'+name+'/frame'}},
  };
  // The API wants links as ["node id as a string", output slot].
  for (const n of Object.values(g)) for (const [k,v] of Object.entries(n.inputs))
    if (Array.isArray(v) && v.length === 2 && typeof v[0] === 'number') n.inputs[k] = [String(v[0]), v[1]];
  const t0 = Date.now();
  const res = await (await fetch(HOST+'/prompt', {method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({prompt:g})})).json();
  if (!res.prompt_id) { console.error(JSON.stringify(res, null, 1).slice(0, 3000)); process.exit(1); }
  let entry;
  for (;;) {
    await new Promise(r => setTimeout(r, 3000));
    entry = (await (await fetch(HOST+'/history/'+res.prompt_id)).json())[res.prompt_id];
    if (entry?.status?.completed || entry?.status?.status_str === 'error') break;
  }
  if (entry.status.status_str === 'error') { console.error(JSON.stringify(entry.status.messages).slice(0, 3000)); process.exit(1); }
  const images = Object.values(entry.outputs).flatMap(o => o.images || []);
  mkdirSync(dir, {recursive:true});
  for (const [i, im] of images.entries()) {
    const q = new URLSearchParams({filename:im.filename, subfolder:im.subfolder, type:im.type});
    writeFileSync(join(dir, 'frame_'+String(i).padStart(3,'0')+'.png'), Buffer.from(await (await fetch(HOST+'/view?'+q)).arrayBuffer()));
  }
  writeFileSync(join(dir, 'take.json'), JSON.stringify({key:keyPath, effect, seed, size, frames, strength, compression, prompt:motion,
    seconds:Math.round((Date.now()-t0)/1000), graph:g}, null, 1));
  console.log('Take', name, images.length, 'frames in', Math.round((Date.now()-t0)/1000), 's ->', dir);
}

function buildWorkflows() {
const base = process.argv[2] || join(homedir(), 'ComfyUI_windows_portable');
const tpl = 'python_embeded/Lib/site-packages/comfyui_workflow_templates_json/templates/video_ltx2_5_i2v.json';
const template = JSON.parse(readFileSync(join(base,tpl),'utf8'));
const graph = template.definitions.subgraphs.find(s => s.nodes.some(n => n.type === 'LTXVImgToVideoInplace'));
const out = fileURLToPath(new URL('../art/review/paper_vfx/', import.meta.url));
mkdirSync(out, {recursive:true});
const positions = [
  [395,0,20], [387,0,755], [384,0,960], [385,0,1150], [386,0,1290],
  [350,640,20], [356,640,220], [364,640,550], [373,640,900], [366,640,1250],
  [357,1260,140], [365,1260,670], [377,1260,1040],
  [339,1700,30], [352,1700,240], [397,1700,420], [388,1700,705],
  [344,2300,600], [367,2670,600], [374,3070,600], [410,3440,600]
];
// Keep the template's sampler, schedule, encoder and both VAEs. Send only the first video latent to decode.
const links = [
  [395,0,350,0], [350,0,357,1], [385,0,357,0], [356,0,357,2], [386,0,366,0],
  [357,0,377,0], [366,0,377,1], [387,0,364,0], [387,0,373,0], [364,0,365,0],
  [373,0,365,1], [365,0,388,1], [365,1,388,2], [384,0,388,0], [339,0,344,0],
  [388,0,344,1], [352,0,344,2], [397,0,344,3], [377,0,344,4], [344,0,367,0],
  [367,0,374,0], [385,0,374,1], [374,0,410,0]
];
for (const [effect,prompt] of Object.entries(poses)) {
  const values = {
    395:['','image'], 364:[camera+' '+prompt],
    373:['scenery, characters, glow, camera move, text, multiple strikes, motion blur, pink paper'],
    356:[512,512,49,1], 366:[49,24,1], 365:[24], 339:[1703,'fixed'],
    410:['paper_vfx/'+effect+'/frame']
  };
  const save = {id:410,type:'SaveImage',size:[450,530],inputs:[{name:'images',type:'IMAGE'}],outputs:[]};
  const nodes = positions.map(([id,x,y],order) => {
    const n = [save, ...graph.nodes, ...template.nodes].find(node=>node.id===id);
    assert(n, 'Unexpected template revision at node '+id);
    const widgets = values[id] ?? n.widgets_values;
    const modelDir = {384:'diffusion_models',385:'vae',386:'vae',387:'text_encoders'}[id];
    if (modelDir) assert(existsSync(join(base,'ComfyUI/models',modelDir,widgets[0])), 'Missing model '+widgets[0]);
    return {id,type:n.type,pos:[x,y],size:n.size,flags:{},order,mode:0,
      inputs:n.inputs.filter(i=>!i.widget).map(i=>({name:i.name,type:i.type,link:null})),
      outputs:n.outputs.map((o,slot_index)=>({name:o.name,type:o.type,links:[],slot_index})),
      properties:{'Node name for S&R':n.type},widgets_values:widgets,
      ...(id===395 ? {title:'Choose the '+effect+' key on magenta'} : {})};
  });
  const byId = id=>nodes.find(n=>n.id===id);
  const wires = links.map(([a,port,b,slot],i)=>{
    const source=byId(a).outputs[port], target=byId(b).inputs[slot];
    assert.equal(source.type,target.type); assert.equal(target.link,null);
    target.link=i+1; source.links.push(i+1);
    return [i+1,a,port,b,slot,source.type];
  });
  for (const n of nodes) {
    assert(n.inputs.every(s=>s.link),n.type+' has a missing input');
    assert(n.id===410 || n.outputs.some(s=>s.links.length),n.type+' is disconnected');
  }
  const workflow={id:randomUUID(),revision:0,last_node_id:410,last_link_id:wires.length,
    nodes,links:wires,groups:[],config:{},extra:{ds:{scale:.38,offset:[75,110]}},version:0.4};
  const file=join(out,'Paper-'+effect+'.json');
  writeFileSync(file,JSON.stringify(workflow,null,2)+'\n',{flag:'wx'});
  console.log(file);
}
}
