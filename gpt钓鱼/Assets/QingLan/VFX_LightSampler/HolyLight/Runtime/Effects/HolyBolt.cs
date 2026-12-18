using UnityEngine;

namespace OddJelly.HolyLight
{
    /// <summary>Holy Bolt: an orb of light flies from source to this object in a shallow arc, a fraying trail and motes
    /// behind it, and lands as a Smite. Place it on the target; Aim() sets both.</summary>
    [AddComponentMenu("Holy Light/Holy Bolt")]
    public class HolyBolt : HolyFx
    {
        [Tooltip("Where it is thrown from, local")] public Vector3 source = new Vector3(0, 1.3f, -7f);
        [Tooltip("Metres a second")] public float speed = 14f;
        [Tooltip("How high its arc rises over the straight line (m)")] public float bow = 0.8f;
        [Tooltip("Where it lands above the origin (a chest), as built")] public float height = 1.15f;
        [Header("Built with the effect")]
        [Tooltip("The orb's systems: one particle each, thrown along the Orb's +Z (the trail and the motes ride on the first)")] public ParticleSystem[] orb = new ParticleSystem[0];
        [Tooltip("The light it carries")] public Light orbLight;

        /// <summary>Seconds from the throw to the hit.</summary>
        public float Travel => Vector3.Distance(source, new Vector3(0, height, 0)) / Mathf.Max(speed, 0.01f);
        public override float Strike => Travel;

        /// <summary>Throws it from a world point at another (the effect moves to the second).</summary>
        public void Aim(Vector3 from, Vector3 to)
        {
            transform.position = to;
            source = transform.InverseTransformPoint(from + new Vector3(0, 1.3f, 0));
            if (Playing) Play();
        }

        Vector3 Path(float t)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(Travel, 1e-4f));
            return Vector3.Lerp(source, new Vector3(0, height, 0), k) + new Vector3(0, Mathf.Sin(k * Mathf.PI) * bow, 0);
        }

        protected override void Layout()
        {
            float travel = Travel;
            var end = new Vector3(0, height, 0);
            foreach (var ps in orb)
            {
                if (!ps) continue;
                // (thrown from the source straight at the target at its speed; the arc is its Velocity over Lifetime, up
                // and down again: bow x pi / travel x cos)
                ps.transform.localPosition = source;
                ps.transform.localRotation = Quaternion.LookRotation(end - source, Vector3.up);
                var main = ps.main;
                main.startSpeed = (end - source).magnitude / Mathf.Max(travel, 1e-4f);
                main.startLifetime = travel;
                main.duration = Mathf.Max(travel, 0.05f);
                var vel = ps.velocityOverLifetime;
                if (vel.enabled)
                {
                    var y = vel.y;
                    y.curveMultiplier = bow * Mathf.PI / Mathf.Max(travel, 1e-4f);
                    vel.y = y;
                }
                var tr = ps.trails;
                // (the trail keeps the last 0.27 s of the flight)
                if (tr.enabled) tr.lifetime = Mathf.Clamp01(8f / 30f / Mathf.Max(travel, 1e-4f));
            }
        }

#if HOLY_LIGHT_VFX
        protected override void VfxValues(UnityEngine.VFX.VisualEffect v)
        {
            if (v.HasVector3("Source")) v.SetVector3("Source", source);
            if (v.HasFloat("Travel")) v.SetFloat("Travel", Travel);
            if (v.HasFloat("Bow")) v.SetFloat("Bow", bow);
        }
#endif

        protected override void Tick(float t)
        {
            if (orbLight) orbLight.transform.localPosition = Path(Mathf.Min(t, Travel));
        }
    }
}
