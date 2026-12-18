using System.Collections.Generic;
using UnityEngine;
#if NATURE_LIGHT_VFX
using UnityEngine.VFX;
#endif

namespace OddJelly.NatureLight
{
    // The ground circles: how the effects' warnings and grounds on the floor draw their circle. Three settings, for the
    // whole project (NatureFx.CircleRim, CircleEdgeFade, CircleOpacity; at start from Resources/NatureLightGroundCircles)
    // and for one effect (its circleRim, circleEdgeFade, circleOpacity; -1 = the project's):
    //   rim        the crisp edge line and rings of the circle (0 none .. 1 as built)
    //   edge fade  the fill fades toward the edge: its alpha x (1 - fade x reach^2); never the rim
    //   opacity    all of it; 0 = not drawn at all
    // Set as shipped (rim 1, edge fade 0, opacity 1) they draw with the pack's shaders as they always did. Any other
    // setting draws them with the tuned twins of those shaders (Nature's Light/Tuned/...), which take the three values.
    public abstract partial class NatureFx
    {
        // ---- the project's settings

        static bool circlesLoaded;
        static float rimAll = 0f, fadeAll = 1f, opacityAll = 1f;
        static Shader groundTuned, markTuned, throughTuned;

        /// <summary>The crisp edge line and rings of every effect's ground circles (0 none .. 1 as built), unless an effect
        /// sets its own. Takes effect on the next frame on everything on the ground.</summary>
        public static float CircleRim { get { LoadCircles(); return rimAll; } set { LoadCircles(); rimAll = Mathf.Clamp01(value); } }
        /// <summary>How much the fill of every ground circle fades toward its edge (0 none .. 1 gone at the edge); the rim
        /// keeps its strength.</summary>
        public static float CircleEdgeFade { get { LoadCircles(); return fadeAll; } set { LoadCircles(); fadeAll = Mathf.Clamp01(value); } }
        /// <summary>How strongly every ground circle is drawn (0 not at all .. 1).</summary>
        public static float CircleOpacity { get { LoadCircles(); return opacityAll; } set { LoadCircles(); opacityAll = Mathf.Clamp01(value); } }

        /// <summary>Reads the project's settings again from Resources/NatureLightGroundCircles (the defaults rim 0, edge fade
        /// 1, opacity 1 if it is not there).</summary>
        public static void ReloadCircles()
        {
            circlesLoaded = true;
            var s = Resources.Load<NatureCircleSettings>(NatureCircleSettings.ResourceName);
            rimAll = s ? Mathf.Clamp01(s.rim) : 0f;
            fadeAll = s ? Mathf.Clamp01(s.edgeFade) : 1f;
            opacityAll = s ? Mathf.Clamp01(s.opacity) : 1f;
            groundTuned = s && s.groundTuned ? s.groundTuned : Shader.Find("Nature's Light/Tuned/Ground");
            markTuned = s && s.markTuned ? s.markTuned : Shader.Find("Nature's Light/Tuned/Mark");
            throughTuned = s && s.markThroughTuned ? s.markThroughTuned : Shader.Find("Nature's Light/Tuned/Mark Through");
        }

        static void LoadCircles() { if (!circlesLoaded) ReloadCircles(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetCircles() { circlesLoaded = false; twins.Clear(); }

        /// <summary>Outside Play mode an effect draws its circles as shipped (the materials it would swap in are made at
        /// run time and must not be saved with a scene). Recording tools that scrub effects in the editor turn this on.</summary>
        public static bool CirclesOutsidePlay;

        /// <summary>True when the three settings are the shipped look (rim 1, edge fade 0, opacity 1).</summary>
        public static bool CirclesAsShipped(Vector3 c) => c.x >= 1f && c.y <= 0f && c.z >= 1f;

        // ---- this effect's

        /// <summary>The settings this effect draws its circles with: its own where set (0..1), else those of the effect it
        /// belongs to, else the project's. x rim, y edge fade, z opacity.</summary>
        public Vector3 Circles
        {
            get
            {
                var up = CircleParent;
                var c = up ? up.Circles : new Vector3(CircleRim, CircleEdgeFade, CircleOpacity);
                return new Vector3(circleRim >= 0f ? Mathf.Clamp01(circleRim) : c.x,
                                   circleEdgeFade >= 0f ? Mathf.Clamp01(circleEdgeFade) : c.y,
                                   circleOpacity >= 0f ? Mathf.Clamp01(circleOpacity) : c.z);
            }
        }

        bool circleParentFound;
        NatureFx circleParent;
        NatureFx CircleParent
        {
            get
            {
                if (!circleParentFound) { circleParentFound = true; circleParent = transform.parent ? transform.parent.GetComponentInParent<NatureFx>(true) : null; }
                return circleParent;
            }
        }

        Vector3 circlesShown = new Vector3(-1f, -1f, -1f);

        /// <summary>Whether the circles should be drawn again (a setting changed here, above or for the project, since the
        /// effect last put its values on its parts). Before that first time nothing is asked for: Play() and Scrub() do it,
        /// at the moments they always did.</summary>
        bool CirclesChanged() => circlesShown.x > -0.5f && Circles != circlesShown;

        static bool CirclesLive => Application.isPlaying || CirclesOutsidePlay;

        // (the shipped material of each renderer that draws a circle, and the tuned twin made of each shipped material:
        // one twin for every effect that uses the material, so they still batch)
        readonly Dictionary<Renderer, Material> shippedOf = new Dictionary<Renderer, Material>();
        readonly HashSet<Renderer> circleHidden = new HashSet<Renderer>();
        static readonly Dictionary<Material, Material> twins = new Dictionary<Material, Material>();

        static Shader TunedFor(Shader s)
        {
            if (!s) return null;
            LoadCircles();
            switch (s.name)
            {
                case "Nature's Light/Ground": return groundTuned;
                case "Nature's Light/Mark": return markTuned;
                case "Nature's Light/Mark Through": return throughTuned;
                default: return null;
            }
        }

        static Material TwinOf(Material shipped, Shader tuned)
        {
            if (twins.TryGetValue(shipped, out var t) && t) return t;
            int queue = shipped.renderQueue;
            t = new Material(shipped) { name = shipped.name + " (tuned)", hideFlags = HideFlags.DontSave };
            t.shader = tuned;
            t.renderQueue = queue;
            return twins[shipped] = t;
        }

        /// <summary>A Particle System part's circle: the shipped material or its tuned twin, the settings in its block, hidden
        /// at opacity 0. Returns the material it now draws with (or m, for a part that is not a circle).</summary>
        Material CirclePart(ParticleSystemRenderer r, Material m, MaterialPropertyBlock b, Vector3 c)
        {
            if (!shippedOf.TryGetValue(r, out var shipped))
            {
                if (!TunedFor(m.shader)) return m;
                shippedOf[r] = shipped = m;
            }
            bool asShipped = !CirclesLive || CirclesAsShipped(c);
            var tuned = asShipped ? null : TunedFor(shipped.shader);
            var want = tuned ? TwinOf(shipped, tuned) : shipped;
            if (r.sharedMaterial != want) r.sharedMaterial = want;
            bool hide = !asShipped && c.z <= 0f;
            if (hide != circleHidden.Contains(r))
            {
                r.forceRenderingOff = hide;
                if (hide) circleHidden.Add(r); else circleHidden.Remove(r);
            }
            if (tuned)
            {
                b.SetFloat("circle_rim", c.x);
                b.SetFloat("circle_edge_fade", c.y);
                b.SetFloat("circle_opacity", c.z);
            }
            return want;
        }

#if NATURE_LIGHT_VFX
        /// <summary>The VFX Graph version: each warning and ground is drawn twice in its graph, by the shipped Shader Graph
        /// and by its tuned twin; CircleShipped and CircleTuned say which one shows (0 or 1, a size factor), the rest the
        /// three settings.</summary>
        void CircleVfx(VisualEffect v, Vector3 c)
        {
            if (!v.HasFloat("CircleShipped")) return;
            bool asShipped = !CirclesLive || CirclesAsShipped(c);
            v.SetFloat("CircleShipped", asShipped ? 1f : 0f);
            v.SetFloat("CircleTuned", !asShipped && c.z > 0f ? 1f : 0f);
            v.SetFloat("CircleRim", c.x);
            v.SetFloat("CircleEdgeFade", c.y);
            v.SetFloat("CircleOpacity", c.z);
        }
#endif
    }
}
