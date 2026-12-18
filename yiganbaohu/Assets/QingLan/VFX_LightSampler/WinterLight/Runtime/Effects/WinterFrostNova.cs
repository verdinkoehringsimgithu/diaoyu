using UnityEngine;

namespace OddJelly.WinterLight
{
    /// <summary>Frost Nova: the caster freezes everything round them. Cold is drawn in for a breath while a six-pointed star of frost is written at their feet; then it breaks out in one blow: rings of low crystals tear out of the floor one after the other, each leaning away from the caster, a ring of rime runs out under them and splinters fly low over the ground. The crystals stand for a moment and slide back into the floor, the nearest first. Place it at the caster's feet; freeze or strike everyone within radius at OnBurst.</summary>
    [AddComponentMenu("Winter Light/Frost Nova")]
    public class WinterFrostNova : WinterFx
    {
        [Tooltip("Seconds the cold gathers before it breaks out")] public float windUp = 0.4f;
        [Tooltip("How far the nova reaches (m)")] public float radius = 5f;
        /// <summary>The cold breaks out: the moment to freeze or strike everyone within radius.</summary>
        public event System.Action<WinterFrostNova> OnBurst;
        public override float Strike => windUp;
        public override float Radius => radius;
        bool burst;
        protected override void OnReset() { burst = false; }
        protected override void Tick(float t) { if (!burst && !Stopping && t >= Strike) { burst = true; OnBurst?.Invoke(this); } }
    }
}
