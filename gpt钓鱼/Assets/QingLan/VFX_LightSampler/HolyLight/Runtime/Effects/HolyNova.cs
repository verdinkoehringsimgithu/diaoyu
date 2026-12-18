using UnityEngine;

namespace OddJelly.HolyLight
{
    /// <summary>Holy Nova: light bursts out of whoever stands here: a flare, a wall of light running outward round them, a ring and its trace on the floor, motes and a few feathers.</summary>
    [AddComponentMenu("Holy Light/Holy Nova")]
    public class HolyNova : HolyFx
    {
        [Tooltip("How far it runs (m)")] public float radius = 6.0f;
        public override float Radius => radius;
    }
}
