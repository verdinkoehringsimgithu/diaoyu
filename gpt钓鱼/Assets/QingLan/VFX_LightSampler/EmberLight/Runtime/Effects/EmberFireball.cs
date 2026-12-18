using UnityEngine;

namespace OddJelly.EmberLight
{
    /// <summary>Fireball: a ball of flame thrown at a target. It kindles in the caster's hand out of embers drawn in, flies with tongues of flame streaming back off it and a tail of embers, and bursts on the target: a ball of tongues thrown out all round, a ring of fire that rolls out low over the floor and is gone, sparks, and a small scorch with embers rising off it. Place it on the target; Aim(from, to) turns it so the ball comes from the caster (its flight as built). Deal the damage at OnImpact, to what stands within builtRadius of the target.</summary>
    [AddComponentMenu("Ember Light/Ember Fireball")]
    public class EmberFireball : EmberFx
    {
        [Tooltip("Seconds the ball kindles in the hand before it is thrown")] public float windUp = 0.4f;
        [Tooltip("Where it is thrown from, as built (the effect's space): Aim turns the effect so this points at the caster")] public Vector3 builtSource = new Vector3(7f, 1.3f, -1f);
        [Tooltip("Seconds the ball flies, from the throw to the hit, as built")] public float builtFlight = 0.416f;
        [Tooltip("How far its ring of fire rolls out when it bursts (m), as built")] public float builtRadius = 2.4f;
        /// <summary>The ball hits the target: the moment to deal the damage.</summary>
        public event System.Action<EmberFireball> OnImpact;
        public override float Strike => windUp;
        /// <summary>Seconds from the start until the ball hits (the wind-up, then its flight).</summary>
        public float ImpactAt => Strike + builtFlight;
        bool impact;

        /// <summary>Throws it from from at to (world points; the effect moves to to and turns so the ball comes from from).</summary>
        public void Aim(Vector3 from, Vector3 to)
        {
            var d = new Vector3(from.x - to.x, 0f, from.z - to.z);
            var b = new Vector3(builtSource.x, 0f, builtSource.z);
            transform.position = to;
            if (d.sqrMagnitude < 1e-4f || b.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(b, d, Vector3.up), 0f);
        }

        protected override void OnReset() { impact = false; }
        protected override void Tick(float t)
        {
            if (Stopping) return;
            if (!impact && t >= ImpactAt) { impact = true; OnImpact?.Invoke(this); }
        }
    }
}
