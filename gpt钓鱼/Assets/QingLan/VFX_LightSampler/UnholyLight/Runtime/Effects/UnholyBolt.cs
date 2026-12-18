using UnityEngine;

namespace OddJelly.UnholyLight
{
    /// <summary>Hex Bolt: two black-hearted motes of red light corkscrew round each other from where it is thrown to the effect, braiding their crimson trails in a shallow arc. Where they meet the target two rings of red light snap shut round it like a hex, flare, and burst into sparks and black chips. Place it on the target; Aim(from, to) turns it so the bolt comes from the thrower (its flight as built). Deal the harm at OnHit.</summary>
    [AddComponentMenu("Unholy Light/Unholy Bolt")]
    public class UnholyBolt : UnholyFx
    {
        [Tooltip("Where it is thrown from, as built (the effect's space): Aim turns the effect so this points at the thrower")] public Vector3 builtSource = new Vector3(0f, 1.3f, -7f);
        /// <summary>The motes reach the target.</summary>
        public event System.Action<UnholyBolt> OnHit;
        bool hit;

        /// <summary>Throws it from from at to (world points; the effect moves to to and turns so the bolt comes from from).</summary>
        public void Aim(Vector3 from, Vector3 to)
        {
            var d = new Vector3(from.x - to.x, 0f, from.z - to.z);
            var b = new Vector3(builtSource.x, 0f, builtSource.z);
            transform.position = to;
            if (d.sqrMagnitude < 1e-4f || b.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(b, d, Vector3.up), 0f);
        }

        protected override void OnReset() { hit = false; }
        protected override void Tick(float t) { if (!hit && !Stopping && t >= Strike) { hit = true; OnHit?.Invoke(this); } }
    }
}
