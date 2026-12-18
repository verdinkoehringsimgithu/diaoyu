// Babylon.js: play the flipbook with a SpriteManager.
// NOT TESTED by the author in Babylon. Written from the Babylon sprite documentation.
// meta = contents of flipbook/<name>.json
export function playFlipbook(scene, dir, meta, { additive = false, loop = false, size = 3 } = {}) {
  const mgr = new BABYLON.SpriteManager('vfx_' + meta.name, dir + (additive ? meta.sheet_additive : meta.sheet_alpha), 1,
    { width: meta.frame_width, height: meta.frame_height }, scene);
  if (additive) mgr.blendMode = BABYLON.Engine.ALPHA_ADD;
  const s = new BABYLON.Sprite('vfx', mgr);
  s.height = size; s.width = size * meta.frame_width / meta.frame_height;
  s.playAnimation(0, meta.frames - 1, loop, meta.frame_ms, () => { if (!loop) { s.dispose(); mgr.dispose(); } });
  return s;
}
