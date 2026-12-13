// Build two single-pass ComfyUI workflows from the locally installed LTX 2.5 I2V template.
// This only writes JSON. No server, model loads, downloads or generation.
import { readFileSync, mkdirSync, writeFileSync, existsSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { randomUUID } from 'node:crypto';
import assert from 'node:assert/strict';

const base = process.argv[2] || join(homedir(), 'ComfyUI_windows_portable');
const tpl = 'python_embeded/Lib/site-packages/comfyui_workflow_templates_json/templates/video_ltx2_5_i2v.json';
const template = JSON.parse(readFileSync(join(base,tpl),'utf8'));
const graph = template.definitions.subgraphs.find(s => s.nodes.some(n => n.type === 'LTXVImgToVideoInplace'));
const out = fileURLToPath(new URL('../art/review/paper_vfx/', import.meta.url));
mkdirSync(out, {recursive:true});

const poses = {
  hit: 'A tiny ivory spark at centre expands once. Red and gold paper diamonds snap outwards, turn edge-on and scatter. Leave the centre empty as the tips fly off. End on empty magenta.',
  slash: 'One gold paper crescent cuts clockwise. Its broad tip sweeps down the right edge. The thin tail chases the tip, leaving only three small triangular paper chips. End on empty magenta.'
};
const camera = 'Locked front view of a single cut-paper effect. Keep the centre fixed. Crisp flat folds, steady colour. Solid unchanging bright magenta background. One continuous motion with no camera movement.';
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
