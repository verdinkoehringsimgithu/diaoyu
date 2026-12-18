using System.Collections.Generic;
using UnityEngine;

namespace OddJelly.StormLight
{
    /// <summary>Thunderclap: the caster claps thunder out round them. For a breath a three-pointed storm sigil is written at their feet and the air crackles; then a ring of lightning and a wall of wind tear outward over the ground, forked bolts racing ahead of them. Hurt or throw back everyone in reach at OnClap.</summary>
    [AddComponentMenu("Storm Light/Thunderclap")]
    public class StormThunderclap : StormFx
    {
        [Tooltip("Seconds it gathers before the clap")] public float windUp = 0.5f;
        [Tooltip("How far the clap reaches (m)")] public float radius = 6f;
        /// <summary>The clap: the moment to hurt or throw back everyone in reach.</summary>
        public event System.Action<StormThunderclap> OnClap;
        public override float Strike => windUp;
        public override float Radius => radius;
        bool clapped;
        protected override void OnReset() { clapped = false; }
        protected override void Tick(float t) { if (!clapped && !Stopping && t >= Strike) { clapped = true; OnClap?.Invoke(this); } }
    }
}
