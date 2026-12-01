(function(root){
 'use strict';
 function check(raw,layers,textures){
  const projection=raw?.general?.orthogonalprojection;
  const area=Number(projection?.width)*Number(projection?.height);
  const major=o=>{const s=Array.isArray(o.size)?o.size:String(o.size||'').trim().split(/\s+/).map(Number);return o.image&&!/models\/util\//i.test(o.image)&&area>0&&s[0]*s[1]>=area*.2;};
  const byId=new Map(layers.map(l=>[l.id,l]));
  // Resolved procedural solids have no file texture; do not treat them as artwork.
  const expected=(raw?.objects||[]).filter(o=>major(o)&&!(byId.get(o.id)?.solid===true&&!byId.get(o.id)?.textureName));
  const visible=l=>{const seen=new Set();while(l){if(l.visible===false||l.alpha===0)return false;if(seen.has(l.id))return false;seen.add(l.id);l=byId.get(l.parent);}return true;};
  const candidates=layers.filter(l=>expected.some(o=>o.id===l.id)&&visible(l));
  const ready=candidates.filter(l=>l.textureName&&textures.has(l.textureName));
  const missing=candidates.filter(l=>!l.textureName||!textures.has(l.textureName));
  return {ok:expected.length===0||(ready.length>0&&missing.length===0),expected:expected.length,visible:candidates.length,ready:ready.length,missing:missing.map(l=>String(l.id)).slice(0,8),reason:expected.length&&(!ready.length||missing.length)?(candidates.length?'主体纹理尚未加载':'主体图层未显示'):''};
 }
 if(typeof module!=='undefined'&&module.exports)module.exports=check;else root.scenoraSceneHealth=check;
})(typeof globalThis!=='undefined'?globalThis:this);
