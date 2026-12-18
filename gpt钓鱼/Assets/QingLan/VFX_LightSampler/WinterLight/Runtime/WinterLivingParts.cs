using UnityEngine;

namespace OddJelly.WinterLight
{
    /// <summary>The living parts of an effect's VFX Graph version: its vines, roots, plants, rune rings, bark and flame,
    /// whose whole shape is posed by their shader as they grow. They are mesh particles on the same shaders as in the
    /// Particle System version, played by the effect they belong to on its clock; nothing to set here.</summary>
    [AddComponentMenu("")]
    public class WinterLivingParts : WinterFx
    {
        WinterFx owner;
        WinterFx Owner => owner ? owner : (owner = transform.parent ? transform.parent.GetComponentInParent<WinterFx>() : null);

        // (the effect it belongs to sets its parts' moving values: Barkskin's blows, Druid's Fire dying down)
        protected override bool PushEveryFrame => Owner && Owner.PushesEveryFrame;
        protected override void Extra(Renderer r, MaterialPropertyBlock b, float t) { if (Owner) Owner.ExtraFrom(r, b, t); }
    }
}
