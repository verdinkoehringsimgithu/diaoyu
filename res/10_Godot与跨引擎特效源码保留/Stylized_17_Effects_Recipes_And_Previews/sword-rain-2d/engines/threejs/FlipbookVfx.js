// Flipbook VFX player for three.js (r150+). Plays <name>_alpha.png / <name>_black.png using <name>.json.
// Usage:
//   const fx = await FlipbookVfx.load('flipbook/', 'tornado-burst-2d', { additive: false });
//   fx.mesh.scale.setScalar(3); scene.add(fx.mesh); fx.play();
//   in the render loop: fx.update(deltaSeconds, camera);
import * as THREE from 'three';

export class FlipbookVfx {
  static async load(dir, name, { additive = false, loop = false, billboard = true } = {}) {
    const meta = await (await fetch(`${dir}${name}.json`)).json();
    const tex = await new THREE.TextureLoader().loadAsync(`${dir}${additive ? meta.sheet_additive : meta.sheet_alpha}`);
    tex.colorSpace = THREE.SRGBColorSpace;
    tex.repeat.set(1 / meta.cols, 1 / meta.rows);
    return new FlipbookVfx(meta, tex, { additive, loop, billboard });
  }

  constructor(meta, tex, { additive, loop, billboard }) {
    this.meta = meta; this.tex = tex; this.loop = loop; this.billboard = billboard;
    this.t = 0; this.playing = false;
    const mat = new THREE.MeshBasicMaterial({
      map: tex, transparent: true, depthWrite: false, side: THREE.DoubleSide,
      blending: additive ? THREE.AdditiveBlending : THREE.NormalBlending,
    });
    // 1 unit tall; width follows the frame aspect
    this.mesh = new THREE.Mesh(new THREE.PlaneGeometry(meta.frame_width / meta.frame_height, 1), mat);
    this.mesh.visible = false;
    this.setFrame(0);
  }

  setFrame(i) {
    const { cols, rows } = this.meta;
    this.tex.offset.set((i % cols) / cols, 1 - (Math.floor(i / cols) + 1) / rows);   // frames run left to right, top to bottom
  }

  play() { this.t = 0; this.playing = true; this.mesh.visible = true; }

  update(dt, camera) {
    if (!this.playing) return;
    this.t += dt * 1000;
    let i = Math.floor(this.t / this.meta.frame_ms);
    if (i >= this.meta.frames) {
      if (!this.loop) { this.playing = false; this.mesh.visible = false; return; }
      this.t %= this.meta.duration_ms; i = Math.min(this.meta.frames - 1, Math.floor(this.t / this.meta.frame_ms));
    }
    this.setFrame(i);
    if (this.billboard && camera) this.mesh.quaternion.copy(camera.quaternion);
  }
}
