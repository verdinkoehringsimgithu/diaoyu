using UnityEngine;

namespace OddJelly.NatureLight
{
    /// <summary>The project's ground circle settings: how every effect's warnings and grounds on the floor draw their
    /// circle, unless an effect sets its own. The asset is Resources/NatureLightGroundCircles in the pack's Runtime
    /// folder; at run time NatureFx.CircleRim, CircleEdgeFade and CircleOpacity change them for everything at once
    /// (a player's option). Rim 1, edge fade 0 and opacity 1 is the look the pack shipped with before 1.1.0.</summary>
    [CreateAssetMenu(menuName = "Nature's Light/Ground Circle Settings", fileName = "NatureLightGroundCircles")]
    public class NatureCircleSettings : ScriptableObject
    {
        /// <summary>The asset's name under Resources/.</summary>
        public const string ResourceName = "NatureLightGroundCircles";

        [Range(0f, 1f), Tooltip("The circle's crisp edge line and rings (0 none .. 1 as built). The ground inside stays.")]
        public float rim = 0f;
        [Range(0f, 1f), Tooltip("How much the fill fades toward the edge (0 none .. 1 gone at the edge). The rim keeps its strength.")]
        public float edgeFade = 1f;
        [Range(0f, 1f), Tooltip("All of it (0: the circles are not drawn at all)")]
        public float opacity = 1f;

        [Header("Kept for player builds (leave as they are)")]
        [Tooltip("The tuned twins of the Ground, Mark and Mark Through shaders: referenced here so a player build takes them along")]
        public Shader groundTuned;
        public Shader markTuned, markThroughTuned;

        void OnValidate() { if (Application.isPlaying) NatureFx.ReloadCircles(); }
    }
}
