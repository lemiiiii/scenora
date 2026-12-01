(function (root) {
  'use strict';
  // Only scene objects are filtered. Package textures, scripts and source bytes stay intact.
  function cleanScene(scene, schema) {
    if (!scene || !Array.isArray(scene.objects)) return scene;
    const widget = /(?:时钟|日期|星期|帧率|自定义文字|赞助|推广|广告|水印|音频条|频谱|媒体集成|clock|date component|weekday|fps counter|frame rate|custom text|sponsor|advertis|watermark|audio bars?|audio spectrum|spectrum visualizer|media info|media integration)/i;
    const hiddenProperties = new Set();
    for (const [key, property] of Object.entries(schema || {})) {
      if (property && property.type === 'bool' && widget.test(String(property.text || '').replace(/<[^>]*>/g, ' '))) hiddenProperties.add(key);
    }
    const removed = new Set();
    const objects = scene.objects;
    const projection = scene.general && scene.general.orthogonalprojection;
    const area = projection ? Number(projection.width) * Number(projection.height) : 0;
    const artwork = o => {
      if (!o.image || /models\/util\//i.test(o.image)) return false;
      const size = Array.isArray(o.size) ? o.size : String(o.size || '').split(/\s+/).map(Number);
      // Unknown-size images are preserved: a filename is not evidence of an overlay.
      return !area || !(size[0] > 0 && size[1] > 0) || size[0] * size[1] > area * 0.1;
    };
    const protectedIds = new Set(objects.filter(artwork).map(o => o.id));
    let expanded;
    do {
      expanded = false;
      for (const o of objects) if (protectedIds.has(o.id) && o.parent != null && !protectedIds.has(o.parent)) { protectedIds.add(o.parent); expanded = true; }
    } while (expanded);
    const isWidget = (o) => {
      // Never delete an artwork-bearing branch based on a name or shared switch.
      if (protectedIds.has(o.id)) return false;
      if (Object.prototype.hasOwnProperty.call(o, 'text')) return true;
      const user = o.visible && typeof o.visible === 'object' && o.visible.user;
      if (typeof user === 'string' && hiddenProperties.has(user)) return true;
      const name = String(o.name || '').replace(/(?:无|有|不带|带)水印(?:版)?/g, '');
      // Image overlays require an exact component label, not a substring in a title.
      if (o.image && !/^models\/util\/(?:solidlayer|composelayer)\.json$/i.test(o.image)) return /^(?:水印|广告|watermark|logo)$/i.test(name.trim());
      return widget.test(name);
    };
    for (const o of objects) if (isWidget(o) && o.id != null) removed.add(o.id);
    // Remove children as well so scripts cannot re-enable a widget's labels/background.
    let changed;
    do {
      changed = false;
      for (const o of objects) if (o.parent != null && removed.has(o.parent) && o.id != null && !removed.has(o.id)) { removed.add(o.id); changed = true; }
    } while (changed);
    return Object.assign({}, scene, { objects: objects.filter(o => !isWidget(o) && !removed.has(o.id)).map(o => { if (!Object.prototype.hasOwnProperty.call(o, 'text')) return o; const container = Object.assign({}, o); delete container.text; return container; }) });
  }
  if (typeof module !== 'undefined' && module.exports) module.exports = cleanScene;
  else root.scenoraCleanScene = cleanScene;
})(typeof globalThis !== 'undefined' ? globalThis : this);
