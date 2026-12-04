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

import {applyScriptedFullscreenFallback} from './runtime/scene/bundle.js';
const fragment={id:124,parent:149,size:[3840,1688],scale:[1,1,1],origin:[1921,555,0],alignment:'center'};
const position=fragment.origin.slice();
applyScriptedFullscreenFallback({general:{orthogonalprojection:{width:3840,height:1920}},layers:[fragment]},{scriptedIds:new Set()});
assert.deepEqual(fragment.origin,position);
const brokenScript={id:2,size:[3840,2160],scale:[1,1,1],origin:[9000,9000,0]};
assert.equal(applyScriptedFullscreenFallback({general:{orthogonalprojection:{width:3840,height:2160}},layers:[brokenScript]},{scriptedIds:new Set([2])}).recentered,1);
console.log('PASS static background fragments retain authored position; opted-in scripted layers recover');

import {applyRenderConfig} from "./runtime/scene/bundle.js";
for(const name of ["ComfyUI_temp_hqtar_00001", "GUIDE_background", "Fluid artwork"]){const s={layers:[{id:17,name,visible:true}]};applyRenderConfig(s,{hideUI:true});assert.equal(s.layers[0].visible,true,name+" artwork must survive UI filtering");}
for(const name of ["UI", "UI panel", "scene_UI_controls"]){const s={layers:[{id:18,name,visible:true}]};applyRenderConfig(s,{hideUI:true});assert.equal(s.layers[0].visible,false,name+" UI component remains hidden");}
console.log("PASS UI filtering preserves ComfyUI artwork and hides separate UI labels");
