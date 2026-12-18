using UnityEngine;

namespace OddJelly.WinterLight
{
    /// <summary>Ice Lance: a long crystal of ice thrown at a target. It forms in the caster's hand out of cold sparkle, flies straight with a trail of frost, and bursts on the target: a flash, splinters thrown on past it along the lance's way, a few crystals jutting out of the floor where it hit, cracks. Place it on the target; Aim(from, to) turns it so the lance comes from the caster (its flight as built). Deal the harm at OnImpact.</summary>
    [AddComponentMenu("Winter Light/Ice Lance")]
    public class WinterIceLance : WinterFx
    {
        [Tooltip("Where it is thrown from, as built (the effect's space): Aim turns the effect so this points at the caster")] public Vector3 builtSource = new Vector3(7f, 1.3f, -1f);
        [Tooltip("When it hits, as built (s from the start: it forms, then flies)")] public float builtHitAt = 0.586f;
        /// <summary>The lance hits the target (the peak): the moment to deal its harm.</summary>
        public event System.Action<WinterIceLance> OnImpact;
        /// <summary>When it hits (s from the start).</summary>
        public float HitAt => builtHitAt;
        bool hit;

        /// <summary>Throws it from from at to (world points; the effect moves to to and turns so the lance comes from from).</summary>
        public void Aim(Vector3 from, Vector3 to)
        {
            var d = new Vector3(from.x - to.x, 0f, from.z - to.z);
            var b = new Vector3(builtSource.x, 0f, builtSource.z);
            transform.position = to;
            if (d.sqrMagnitude < 1e-4f || b.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(b, d, Vector3.up), 0f);
        }

        protected override void OnReset() { hit = false; }
        protected override void Tick(float t) { if (!hit && !Stopping && t >= builtHitAt) { hit = true; OnImpact?.Invoke(this); } }
    }
}
