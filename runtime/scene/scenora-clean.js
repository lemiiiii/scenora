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
    const isWidget = (o) => {
      if (Object.prototype.hasOwnProperty.call(o, 'text')) return true;
      // Artwork filenames may describe a baked-in watermark. That does not make
      // the entire image a removable overlay (e.g. 小鸟游星野…有水印).
      const name = String(o.name || '').replace(/(?:无|有|不带|带)水印(?:版)?/g, '');
      if (widget.test(name)) return true;
      const user = o.visible && typeof o.visible === 'object' && o.visible.user;
      return typeof user === 'string' && hiddenProperties.has(user);
    };
    for (const o of objects) if (isWidget(o) && o.id != null) removed.add(o.id);
    // Remove children as well so scripts cannot re-enable a widget's labels/background.
    let changed;
    do {
      changed = false;
      for (const o of objects) if (o.parent != null && removed.has(o.parent) && o.id != null && !removed.has(o.id)) { removed.add(o.id); changed = true; }
    } while (changed);
    return Object.assign({}, scene, { objects: objects.filter(o => !isWidget(o) && !removed.has(o.id)) });
  }
  if (typeof module !== 'undefined' && module.exports) module.exports = cleanScene;
  else root.scenoraCleanScene = cleanScene;
})(typeof globalThis !== 'undefined' ? globalThis : this);
