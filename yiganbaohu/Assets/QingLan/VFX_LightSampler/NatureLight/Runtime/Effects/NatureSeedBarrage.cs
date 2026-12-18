using UnityEngine;

namespace OddJelly.NatureLight
{
    /// <summary>Seed Barrage: a volley of glowing seeds is flung in shallow arcs onto the ground round the target; each bursts where it lands, cracks the ground and sprouts a tuft of light that withers away. Place it on the target; Aim(from, to) turns it so the seeds come from the thrower (their flights as built). Deal the harm at each OnSeedHit (the world point it landed on).</summary>
    [AddComponentMenu("Nature's Light/Seed Barrage")]
    public class NatureSeedBarrage : NatureFx
    {
        [Tooltip("When each seed lands (s), as built")] public float[] builtLandings = new float[0];
        [Tooltip("Where each seed lands, as built (the effect's space)")] public Vector3[] builtSpots = new Vector3[0];
        /// <summary>A seed lands (the world point it landed on).</summary>
        public event System.Action<NatureSeedBarrage, Vector3> OnSeedHit;
        int landed;

        [Tooltip("Where it is thrown from, as built (the effect's space): Aim turns the effect so this points at the thrower")] public Vector3 builtSource = new Vector3(0f, 0f, -6.5f);

        /// <summary>Throws it from from at to (world points; the effect moves to to and turns so it comes from from).</summary>
        public void Aim(Vector3 from, Vector3 to)
        {
            var d = new Vector3(from.x - to.x, 0f, from.z - to.z);
            var b = new Vector3(builtSource.x, 0f, builtSource.z);
            transform.position = to;
            if (d.sqrMagnitude < 1e-4f || b.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(b, d, Vector3.up), 0f);
        }

        protected override void OnReset() { landed = 0; }

        protected override void Tick(float t)
        {
            if (Stopping) return;
            // (the count goes up in a statement of its own: ?.Invoke with nobody listening does not work out its arguments)
            while (landed < builtLandings.Length && t >= builtLandings[landed])
            {
                int i = landed++;
                var at = i < builtSpots.Length ? transform.TransformPoint(builtSpots[i]) : transform.position;
                OnSeedHit?.Invoke(this, at);
            }
        }
    }
}
