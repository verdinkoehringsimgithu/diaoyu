using UnityEngine;

namespace OddJelly.EmberLight
{
    /// <summary>The living parts of an effect's VFX Graph version: its flames, magic circles, runes, lightning and streams,
    /// whose whole shape is posed by their shader as they move. They are mesh particles on the same shaders as in the
    /// Particle System version, played by the effect they belong to on its clock; nothing to set here.</summary>
    [AddComponentMenu("")]
    public class EmberLivingParts : EmberFx
    {
        EmberFx owner;
        EmberFx Owner => owner ? owner : (owner = transform.parent ? transform.parent.GetComponentInParent<EmberFx>() : null);

        // (the effect it belongs to sets its parts' moving values)
        protected override bool PushEveryFrame => Owner && Owner.PushesEveryFrame;
        protected override void Extra(Renderer r, MaterialPropertyBlock b, float t) { if (Owner) Owner.ExtraFrom(r, b, t); }
    }
}
