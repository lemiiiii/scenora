import assert from 'node:assert/strict';
import {applyTimeVariation} from './runtime/scene/bundle.js';
const layers=[];
for(const parent of [1,2,3]) for(let i=0;i<4;i++) layers.push({id:layers.length+10,parent,name:parent===1?['morning','day','dusk','night'][i]:String(i),__visibleRaw:{user:{name:'display',condition:String(i)},value:false}});
const scene={layers};
const selected=()=>layers.filter(x=>x.visible).map(x=>x.id);
const t=applyTimeVariation(scene,{time:'3'});
assert.deepEqual(selected(),[13,17,21]);
layers.forEach(x=>x.visible=false);t.reassert();assert.deepEqual(selected(),[13,17,21]);
t.pin('0');assert.deepEqual(selected(),[10,14,18]);
const clock=applyTimeVariation(scene,{hour:12});assert.deepEqual(selected(),[11,15,19]);
assert.equal(clock.mode,'clock');
const ordinary={layers:[{id:1,name:'image',visible:true}]};assert.equal(applyTimeVariation(ordinary),null);assert.equal(ordinary.layers[0].visible,true);
console.log('PASS time selection preserves all matching sky/building/character layers, pin, reassert, clock and non-time scenes');
import fs from 'node:fs';const src=fs.readFileSync('runtime/scene/bundle.js','utf8');const block=s=>s.slice(s.indexOf('export function applyTimeVariation('),s.indexOf('// ===== /TIME-VARIATION ====='));
for(const p of ['runtime/scene/we-scene-bundle.js','runtime/scene/core/we-scene-bundle.js'])assert.equal(block(fs.readFileSync(p,'utf8')),block(src));
console.log('PASS browser and source renderer implementations match');

