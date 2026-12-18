using System.Collections.Generic;
using UnityEngine;

namespace OddJelly.StormLight
{
    /// <summary>Lightning Bolt: a forked bolt from the caster's hand to the target. Sparks and a crackle gather at the hand, then the bolt cracks across in one stroke and strikes again a moment later. Place it on the target; Aim(from, to) turns it so the bolt comes from the caster (its length as built). Deal the harm at OnImpact.</summary>
    [AddComponentMenu("Storm Light/Lightning Bolt")]
    public class StormLightningBolt : StormFx
    {
        [Tooltip("Where it is cast from, as built (the effect's space): Aim turns the effect so this points at the caster")] public Vector3 builtSource = new Vector3(7f, 1.3f, -1f);
        [Tooltip("Seconds the crackle gathers before the bolt strikes")] public float windUp = 0.35f;
        /// <summary>The bolt strikes: the moment to deal its harm.</summary>
        public event System.Action<StormLightningBolt> OnImpact;
        public override float Strike => windUp;
        bool struck;
        protected override void OnReset() { struck = false; }
        protected override void Tick(float t) { if (!struck && !Stopping && t >= Strike) { struck = true; OnImpact?.Invoke(this); } }

        /// <summary>Casts it from from at to (world points): the effect moves to to and turns so it comes from from (its flight as built).</summary>
        public void Aim(Vector3 from, Vector3 to)
        {
            var d = new Vector3(from.x - to.x, 0f, from.z - to.z);
            var b = new Vector3(builtSource.x, 0f, builtSource.z);
            transform.position = to;
            if (d.sqrMagnitude < 1e-4f || b.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(b, d, Vector3.up), 0f);
        }
    }
}
