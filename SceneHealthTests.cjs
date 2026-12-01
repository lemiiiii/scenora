const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const box={module:{exports:{}}};vm.runInNewContext(fs.readFileSync('runtime/scene/scenora-health.js','utf8'),box);const check=box.module.exports;
const raw={general:{orthogonalprojection:{width:1920,height:1080}},objects:[{id:1,image:'main.json',size:'1920 1080'},{id:2,image:'hair.json',size:'50 50'}]};
const full={id:1,image:'main.json',size:[1920,1080],textureName:'main',visible:true};
const hair={id:2,image:'hair.json',size:[50,50],textureName:'hair',visible:true};
assert(!check(raw,[hair],new Set(['hair'])).ok,'moving hair is not full artwork');
assert(!check(raw,[full],new Set()).ok,'missing texture must not pass');
assert(check(raw,[full,hair],new Set(['main','hair'])).ok,'valid dark artwork is accepted without pixel brightness heuristic');
assert(!check(raw,[{...full,parent:9},{id:9,visible:false}],new Set(['main'])).ok,'hidden parent suppresses artwork');
assert(check({objects:[{id:3,particle:'snow'}]},[{id:3}],new Set()).ok,'particle-only scenes are valid');
assert(check({objects:[{id:4,image:'models/util/solidlayer.json'}]},[],new Set()).ok,'solid-only scenes are valid');
console.log('PASS missing/hidden artwork, missing textures, dark artwork, pure particles and solid scenes');

const two={...raw,objects:[...raw.objects,{id:7,image:'character.json',size:'1600 1080'}]};
assert(!check(two,[full,{...full,id:7,textureName:'missing'}],new Set(['main'])).ok,'partial major texture load must not pass');
console.log('PASS partially loaded major layers are rejected');

const snow={id:415,image:"models/solid_instance_model.json",size:"2000 2000"};
assert(check({...raw,objects:[...raw.objects,snow]},[full,{...snow,solid:true,visible:true}],new Set(["main"])).ok,"procedural snow solid needs no file texture");
assert(!check({...raw,objects:[...raw.objects,snow]},[{...snow,solid:true,visible:true}],new Set()).ok,"solid cannot substitute for missing artwork");
assert(!check(raw,[{...full,solid:true}],new Set()).ok,"textured solids still require their texture");
