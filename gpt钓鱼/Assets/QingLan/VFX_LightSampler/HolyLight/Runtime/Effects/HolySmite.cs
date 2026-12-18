using UnityEngine;

namespace OddJelly.HolyLight
{
    /// <summary>Smite: a blow of light lands on someone. A hot cross and a turning star at the chest, a ring thrown out, a ring along the floor, sparks, a bolt from above, a mark on the floor.</summary>
    [AddComponentMenu("Holy Light/Holy Smite")]
    public class HolySmite : HolyFx
    {
        [Tooltip("Its size (1: as built, a blow at a chest 1.15 m up)")] public float radius = 1.0f;
        public override float Radius => radius;
    }
}
