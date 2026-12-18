using UnityEngine;

namespace OddJelly.ArcaneLight
{
    /// <summary>Arcane Missiles: bolts of light leave the caster's hand one after another, fan out and curve back in on the target, each striking with a small, sharp snap. Place it on the target; Aim(from, to) turns it so the bolts come from the caster (their flight as built). Deal the harm at OnHit, once for each bolt.</summary>
    [AddComponentMenu("Arcane Light/Arcane Missiles")]
    public class ArcaneMissiles : ArcaneFx
    {
        [Tooltip("Where they are cast from, as built (the effect's space): Aim turns the effect so this points at the caster")] public Vector3 builtSource = new Vector3(0f, 1.4f, -7f);
        [Tooltip("Where they strike, above the effect's origin (a chest, m), as built")] public float height = 1.15f;
        [Tooltip("How many bolts, as built")] public int count = 5;
        [Tooltip("Seconds between one bolt leaving and the next, as built")] public float interval = 0.14f;
        [Tooltip("How far out each bolt swings before it curves in (m), as built")] public float curve = 2.8f;
        [Tooltip("Metres a second along a straight line, as built")] public float speed = 15f;
        /// <summary>A bolt strikes (which one, 0 first): the moment to deal its harm.</summary>
        public event System.Action<ArcaneMissiles, int> OnHit;
        [Tooltip("Seconds a bolt flies, as built (a little longer on its curve than on a straight line)")] public float builtTravel = 0.57f;
        /// <summary>Seconds a bolt flies.</summary>
        public float Travel => builtTravel;
        int struck;

        /// <summary>Casts them from from at to (world points; the effect moves to to and turns so the bolts come from from).</summary>
        public void Aim(Vector3 from, Vector3 to)
        {
            var d = new Vector3(from.x - to.x, 0f, from.z - to.z);
            var b = new Vector3(builtSource.x, 0f, builtSource.z);
            transform.position = to;
            if (d.sqrMagnitude < 1e-4f || b.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(b, d, Vector3.up), 0f);
        }

        protected override void OnReset() { struck = 0; }
        protected override void Tick(float t)
        {
            if (Stopping) return;
            // (the first bolt leaves a tenth of a second in, the others an interval apart; each strikes Travel later)
            // (the count goes up in a statement of its own: with nobody listening, ?.Invoke does not work out its arguments,
            // a ++ among them never happens and the loop never ends: Gravity Well's prefab hung Unity at 0.05 s this way)
            while (struck < count && t >= 0.1f + interval * struck + Travel) { int i = struck++; OnHit?.Invoke(this, i); }
        }
    }
}
