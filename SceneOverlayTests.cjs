const assert = require('node:assert/strict');
const sandbox = {module:{exports:{}}}; require('node:vm').runInNewContext(require('node:fs').readFileSync('./runtime/scene/scenora-clean.js','utf8'),sandbox); const clean = sandbox.module.exports;
const scene = {general:{orthogonalprojection:{width:1920,height:1080}},objects:[
{id:1,name:'星海人物',image:'main.json'},
{id:2,name:'clock',visible:{script:'return true'}},
{id:3,parent:2,name:'background'},
{id:4,parent:3,name:'icon'},
{id:5,name:'unnamed',text:{value:'作者推广'}},
{id:6,name:'纯色',visible:{user:'randomKey',value:true}},
{id:7,name:'发丝音频响应',image:'hair.json'},
{id:8,name:'萤火虫',particle:'firefly.json'},
{id:9,name:'watermark',image:'logo.json',size:'120 60'}
]};
const schema={randomKey:{type:'bool',text:'<b>音频条 Audio Bar'},other:{type:'bool',text:'发丝音频响应'}};
const before=JSON.stringify(scene);
assert.deepEqual(clean(scene,schema).objects.map(o=>o.id),[1,7,8]);
assert.equal(JSON.stringify(scene),before);
assert.deepEqual(clean(scene,null).objects.map(o=>o.id),[1,6,7,8]);
assert.equal(JSON.stringify(clean({objects:[]},null)),JSON.stringify({objects:[]}));
const fs=require('node:fs');
if(fs.existsSync('data/scene.json')){
 const original=JSON.parse(fs.readFileSync('data/scene.json','utf8').replace(/^\uFEFF/,''));
 const project=JSON.parse(fs.readFileSync('data/project.json','utf8').replace(/^\uFEFF/,''));
 const result=clean(original,project.general.properties);
 assert(result.objects.some(o=>o.id===582));
 assert(result.objects.some(o=>o.id===270));
 assert(!result.objects.some(o=>'text' in o || [230,2089,648,433].includes(o.id)));
 console.log('PASS real scene: artwork and particles kept; text/audio/media/sponsor removed');
}
console.log('PASS generic scene overlay filtering, descendants, original immutability, missing schema');
const art={general:{orthogonalprojection:{width:1920,height:1080}},objects:[{id:20,name:'小鸟游星野沙滩泳装有水印——夜莺Night',image:'main.json'},{id:21,name:'人物无水印版',image:'main2.json'},{id:22,name:'水印',image:'logo.json',size:'120 60'},{id:23,name:'广告',text:'text'}]};
assert.deepEqual(clean(art).objects.map(o=>o.id),[20,21]);
console.log('PASS baked-in watermark descriptions keep artwork; independent overlays still removed');

const mixed={general:{orthogonalprojection:{width:1920,height:1080}},objects:[
{id:1,name:'广告时钟组'}, {id:2,parent:1,name:'background',image:'main.json',size:'1920 1080'},
{id:3,parent:1,text:'广告文字'}, {id:4,name:'watermark',image:'unknown.json'},
{id:5,text:'parent text'}, {id:6,parent:5,image:'character.json',size:'1000 1000'}]};
const mixedResult=clean(mixed);
assert.deepEqual(mixedResult.objects.map(o=>o.id),[1,2,4,5,6]);
assert(!mixedResult.objects.some(o=>'text' in o));
assert('text' in mixed.objects[4]);
console.log('PASS shared groups, unknown-size artwork, and text parents preserve artwork transforms');
const utility={general:{orthogonalprojection:{width:1920,height:1080}},objects:[
{id:1,name:'音频条1',image:'models/util/solidlayer.json',size:'1000 256'},
{id:2,name:'音频条2',image:'models/util/composelayer.json',size:'1000 256'},
{id:3,name:'窗户',image:'models/window.json',size:'1920 850'},
{id:4,name:'纯色',image:'models/util/solidlayer.json',size:'1000 256'}]};
assert.deepEqual(clean(utility).objects.map(o=>o.id),[3,4]);
console.log('PASS utility audio backplates removed without deleting artwork or unnamed solid geometry');
