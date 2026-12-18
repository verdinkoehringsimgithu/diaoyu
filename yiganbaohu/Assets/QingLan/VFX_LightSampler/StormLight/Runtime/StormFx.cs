using System.Collections.Generic;
using UnityEngine;
#if STORM_LIGHT_VFX
using UnityEngine.VFX;
#endif

namespace OddJelly.StormLight
{
    /// <summary>
    /// One Storm Light effect, made of Unity's own particle tools. The same component drives either version:
    /// <list type="bullet">
    /// <item><b>Particle System</b> (Built-in and URP): the GameObject's root Particle System is a container; its
    /// children are the parts (columns of light, flares, sparks, the marks and grounds on the floor), each an ordinary
    /// Particle System whose timing lives in its modules (Start Delay, Start Lifetime, the curves). Select the prefab
    /// and the Scene view plays it, as any Particle System.</item>
    /// <item><b>VFX Graph</b> (URP, with the Visual Effect Graph package): a Visual Effect whose graph holds the parts as
    /// systems; this component hands it the exposed properties (Tint, Core, Accent, Brightness, WindUp, Fade...).</item>
    /// </list>
    /// What this component adds on top: Play / Stop (fading what shows over the seconds given), the gameplay values
    /// (the wind-up moves every beat after the strike, the radius scales its reach), colours and brightness on every
    /// part, the effect's few real lights on its clock, the gameplay calls of the effects that have them (Aim, Hit,
    /// Shatter, Trigger, Launch, End), and an exact clock for recordings and timelines (<see cref="Scrub"/>).
    ///
    /// The clock: in play the systems run on Unity's time, with fixed random seeds, so an effect plays the same way
    /// every time. <see cref="exactClock"/> (or Scrub) shows the moment exactly, at any frame rate.
    /// </summary>
    public abstract partial class StormFx : MonoBehaviour
    {
        public enum Timing
        {
            /// <summary>As built: its Start Delay and Start Lifetime are left alone.</summary>
            Fixed,
            /// <summary>Starts at the strike: Start Delay = strike + offset.</summary>
            AtStrike,
            /// <summary>Lives through the wind-up: Start Lifetime = strike x scale + offset (its curves stretch with it).</summary>
            WindUp,
            /// <summary>Emits over a share of the wind-up: Start Delay = strike x scale, Duration = strike x span.</summary>
            Stretch,
        }

        public enum ScaleWith { None, Flat, Uniform }

        public enum Kind
        {
            /// <summary>A part of the effect's timeline (a column, a flare, a floor glow): faded when it is all let go.</summary>
            Piece,
            /// <summary>Particles (sparks, motes, streaks): they stop and fade whenever the effect lets go.</summary>
            Emitter,
            /// <summary>Hazard Ground on the floor: it goes out its own way (its end) when the effect lets go.</summary>
            Ground,
            /// <summary>A warning on the floor: it is called off when the effect lets go.</summary>
            Mark,
            /// <summary>Shown when a gameplay call asks for it (Hit, Shatter, Trigger): no emission of its own.</summary>
            Event,
        }

        /// <summary>A part of the effect and how it follows the gameplay values.</summary>
        [System.Serializable]
        public class Part
        {
            public ParticleSystem system;
            public Kind kind;
            public Timing timing;
            [Tooltip("Its Start Delay as built (s)")] public float delay;
            [Tooltip("AtStrike: seconds after the strike. WindUp: seconds added to the scaled wind-up.")] public float offset;
            [Tooltip("WindUp: the lifetime's share of the wind-up")] public float scale = 1f;
            [Tooltip("How the part follows the radius: Flat scales it on the ground (x, z), Uniform every way")] public ScaleWith radius;
            [Tooltip("Event parts: the call that shows them (hit, shatter, shelter) and how many particles each time")] public string key;
            public int count = 1;
            [Range(0f, 1f), Tooltip("Its colour: 0 the effect's tint .. 1 its accent (sparks cooling, every other stream)")] public float accent;
            [Range(0f, 1f), Tooltip("Its colour after that, toward the core: 0.55 the storm's pale blue-white, 1 the core's white")] public float core;
            [Tooltip("Its second colour (lightning's and streams' own mix) is the pale blue-white instead of the accent: wind")] public bool secondPale;
            [Tooltip("Stretch: its emitting's share of the wind-up")] public float span;
            [Tooltip("Its particles run on a clock of the effect's own instead of the effect's (Time Stop's caught sparks: slowed, held still, let go)")] public bool ownClock;
        }

        /// <summary>A flash of real light on the effect's clock: up over attack from its moment, held, down over release.</summary>
        [System.Serializable]
        public class Flash
        {
            public Light light;
            public float energy = 2f;
            [Tooltip("Seconds from the start (or after the strike, when At Strike)")] public float at;
            public bool atStrike;
            [Tooltip("Its attack lasts the whole wind-up (a light that rises until the strike)")] public bool attackIsWindUp;
            public float attack = 0.05f, hold = 0.05f, release = 0.5f;
            [Tooltip("Its reach at the built radius (m); it grows with the radius")] public float range = 5f;
            [Tooltip("Lit by a gameplay call (shatter) rather than at a moment")] public string key;
            [Tooltip("Its colour: how much of the tint, the core and the accent (Sunbeam's sunlight is core and accent)")] public Vector3 mix = new Vector3(0.5f, 0.5f, 0f);
            [Tooltip("A light that travels (with a streak): its place in the effect's space by the effect's clock (empty: it stays)")] public AnimationCurve pathX, pathY, pathZ;
            [Tooltip("A light the effect drives (a flash at every tick): its intensity by the effect's clock, times energy (empty: the pulse above)")] public AnimationCurve curve;
            [Tooltip("While it lasts, the curve from here on repeats every Loop Period s (0: it does not)")] public float loopFrom, loopPeriod;
        }

        /// <summary>A moment the effect lets go of what shows by itself (as Stop() does, without ending the effect).</summary>
        [System.Serializable]
        public class ReleaseMoment
        {
            [Tooltip("Seconds from the start (or before the end, when From End)")] public float at;
            public bool fromEnd;
            public float secs = 0.8f;
            [Tooltip("Everything fades, not only the particles")] public bool all;
            [Tooltip("Its grounds and warnings go out too")] public bool grounds;
            [Tooltip("Only when it is not looping (a held beam carries on)")] public bool unlessLooping;
            [Tooltip("Only these (empty: as All says)")] public List<ParticleSystem> only = new List<ParticleSystem>();
        }

        /// <summary>An effect this one starts: its parts are children of this one's, its clock runs from when.</summary>
        [System.Serializable]
        public class ChildFx
        {
            public StormFx fx;
            [Tooltip("Seconds from the start (or after the strike, when At Strike)")] public float when;
            public bool atStrike;
        }

        [Tooltip("Plays when the scene starts")] public bool autoplay = true;
        [Tooltip("Plays again 0.6 s after it ends")] public bool looping;
        [Tooltip("Destroys the GameObject when it has played (spells cast from code)")] public bool destroyWhenDone = true;
        [Tooltip("Re-simulates to its clock every frame: the same frame at any frame rate (Particle System version; costs more as it ages)")] public bool exactClock;
        [ColorUsage(false, true)] public Color tint = new Color(0.22f, 0.38f, 1f);
        [ColorUsage(false, true)] public Color core = new Color(1f, 0.97f, 0.86f);
        public Color accent = new Color(1f, 0.86f, 0.35f);
        [Tooltip("The dark at the heart of its light: black hearts, cracks, cores, drawn over the light")] public Color shade = new Color(0f, 0.01f, 0.05f);
        [Range(0f, 4f)] public float brightness = 1f;

        [Header("Ground circles (-1: the project's, see StormFx.CircleRim)")]
        [Range(-1f, 1f), Tooltip("The crisp edge line and rings of its warnings and grounds on the floor (0 none .. 1 as built); -1: the project's")]
        public float circleRim = -1f;
        [Range(-1f, 1f), Tooltip("How much their fill fades toward the edge (0 none .. 1 gone at the edge; the rim keeps its strength); -1: the project's")]
        public float circleEdgeFade = -1f;
        [Range(-1f, 1f), Tooltip("All of them (0: not drawn at all); -1: the project's")]
        public float circleOpacity = -1f;

        [Header("Built with the effect")]
        [Tooltip("Seconds the effect lasts at the built strike moment (1e9: until it is stopped)")] public float baseDuration = 2f;
        [Tooltip("The strike moment the parts were built at (s); 0 for effects without one")] public float baseStrike;
        [Tooltip("The radius the parts were built at (m)")] public float baseRadius = 1f;
        [Tooltip("The colours the parts were built in: a ground or warning keeps its own shades of them when recoloured")] public Color baseTint = new Color(0.22f, 0.38f, 1f), baseCore = new Color(1f, 0.97f, 0.86f);
        public List<Part> parts = new List<Part>();
        public List<Flash> flashes = new List<Flash>();
        [UnityEngine.Serialization.FormerlySerializedAs("lettings")] public List<ReleaseMoment> releaseMoments = new List<ReleaseMoment>();
        public List<ChildFx> children = new List<ChildFx>();

        /// <summary>Stand-in figures belong in previews (the showcase reads this).</summary>
        public virtual bool WantsFigure => true;
        /// <summary>Set when another effect drives this one from its own clock: Update leaves it alone.</summary>
        public bool Driven { get => isChild || driven; set => driven = value; }
        [Tooltip("Started by the effect it belongs to: it does not play by itself"), HideInInspector] public bool isChild;
        bool driven;
        public float T { get; private set; }
        public bool Playing { get; private set; }
        /// <summary>True from Stop() until it plays again.</summary>
        public bool Stopping { get; private set; }
        /// <summary>Its clock has run out, or it has faded out after Stop().</summary>
        public bool Done => T >= Duration || (Stopping && T >= stopAt);
        /// <summary>The strike moment now (the effects with a wind-up: windUp).</summary>
        public virtual float Strike => baseStrike;
        /// <summary>The radius now (the effects with one: radius).</summary>
        public virtual float Radius => baseRadius;
        public float Duration => endAt >= 0f ? endAt : BuiltDuration >= 1e8f ? BuiltDuration : BuiltDuration + (Strike - baseStrike);
        /// <summary>How long it lasts as built (1e9: until it is stopped); an effect whose length is a setting says so.</summary>
        protected virtual float BuiltDuration => baseDuration;

        public const float VfxStep = 1f / 60f;

        // ---- state of a play: what was called and when (Scrub plays it again in order)
        protected struct Call { public float at; public string what; public Vector4 v; public bool all, grounds; }
        readonly List<Call> calls = new List<Call>();
        readonly HashSet<int> releasesDone = new HashSet<int>(), plannedDone = new HashSet<int>();
        /// <summary>Calls an effect makes by itself at built moments (a demo's blows on the Mana Shield): filled by
        /// Layout(), done when their moment comes, in play and in Scrub alike.</summary>
        protected readonly List<Call> planned = new List<Call>();
        float rest, stopAt = float.PositiveInfinity, endAt = -1f;
        float letFrom = -1f, letSecs;
#pragma warning disable 0414 // (read by the VFX Graph path, which compiles only with its package)
        bool letAll, letAny;
#pragma warning restore 0414
        readonly HashSet<Renderer> let = new HashSet<Renderer>();
        readonly HashSet<string> lit = new HashSet<string>();
        readonly Dictionary<string, float> litAt = new Dictionary<string, float>();
        float shift;                       // (a child: how far its parts' delays are moved, its clock = parent's - shift)
        float builtShown;                  // (an effect that waits: the moment of its built timeline its systems stand at)
        bool held;                         // (and whether they are held still there)
        ParticleSystem rootSystem;
        MaterialPropertyBlock block;
        readonly Dictionary<Renderer, float> intensities = new Dictionary<Renderer, float>();
        Dictionary<Renderer, Vector3> accents;   // (each part's share of the accent and of the core and its pale second, by its renderer; made when first asked)
        Color shownTint, shownCore, shownAccent, shownShade;
        Quaternion shownRotation = Quaternion.identity;
        float shownBrightness = -1f;
#pragma warning disable 0414
        protected bool replaying;
#pragma warning restore 0414

        ParticleSystem Root => rootSystem ? rootSystem : (rootSystem = GetComponent<ParticleSystem>());
#if STORM_LIGHT_VFX
        VisualEffect ve;
        VisualEffect Ve => ve ? ve : (ve = GetComponent<VisualEffect>());
        bool IsVfx => Ve != null;
        readonly HashSet<StormFx> childStarted = new HashSet<StormFx>();
        Vector3 baseScale = Vector3.one;
        bool scaled;
#else
        bool IsVfx => false;
#endif

        protected virtual void Start() { if (autoplay && !Driven && !Playing) Play(); }

        void OnValidate() { if (Playing) Recolour(); }

        /// <summary>Plays it from the start, with the gameplay values and colours as they are now.</summary>
        public virtual void Play()
        {
            Reset();
            Playing = true;
            Apply();
#if STORM_LIGHT_VFX
            if (IsVfx) PlayVfx();
            else
#endif
            {
                // (stopped and cleared first: a system's duration can only change while it is stopped)
                Root.Simulate(0f, true, true, false);
                Root.Play(true);
            }
            foreach (var c in children) if (On(c)) { c.fx.Driven = true; c.fx.Reset(); c.fx.Playing = true; }
            Advance(0f);
        }

        void Reset()
        {
            ResetState();
            if (!IsVfx && Root) Root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void ResetState()
        {
            // (an effect lays itself out from its settings first)
            Layout();
            T = 0f;
            Stopping = false;
            stopAt = float.PositiveInfinity;
            endAt = -1f;
            letFrom = -1f;
            letAll = letAny = false;
            let.Clear();
            calls.Clear();
            releasesDone.Clear();
            plannedDone.Clear();
            lit.Clear();
            litAt.Clear();
            builtShown = 0f;
            held = false;
            OnReset();
#if STORM_LIGHT_VFX
            childStarted.Clear();
#endif
            foreach (var c in children) if (On(c)) { c.fx.ResetState(); c.fx.Playing = true; }
        }

        /// <summary>A parent effect lets go of this one at t of this one's clock.</summary>
        internal void ReleaseAt(float t, float secs, bool all, bool grounds)
        {
            T = t;
            Do(new Call { at = t, what = "letgo", v = new Vector4(secs, 0, 0, 0), all = all, grounds = grounds });
        }

        /// <summary>Carries on from the start of its clock without starting over (a held loop).</summary>
        protected void Restart()
        {
            T = 0f;
            Playing = true;
            releasesDone.Clear();
        }

        /// <summary>Ends it early: what shows fades out over secs and nothing new starts (its particles stop, its grounds
        /// and warnings go out, the effects it started stop too); then it ends as usual (and is gone, with
        /// destroyWhenDone). It also turns looping off. Play() starts it again.</summary>
        public void Stop(float secs = 0.3f)
        {
            looping = false;
            if (!Playing || Stopping) return;
            Do(new Call { at = T, what = "stop", v = new Vector4(Mathf.Max(secs, 0f), 0, 0, 0) });
        }

        /// <summary>Shows the moment t from a fresh Play() exactly (recordings, previews, timelines): its particles simulated to
        /// it, with the calls made since Play() (Stop, Hit, Shatter...) at their moments.</summary>
        public void Scrub(float t)
        {
            t = Mathf.Max(t, 0f);
            var due = new List<Call>(calls);
            due.Sort((a, b) => a.at.CompareTo(b.at));
            // (the calls are made again in order: forget what they did)
            ResetState();
            // (the calls made since Play() are kept: a later Scrub makes them again too)
            calls.AddRange(due);
            Playing = true;
            replaying = true;
#if STORM_LIGHT_VFX
            if (IsVfx) ScrubVfx(t, due);
            else
#endif
            {
                // (Unity's own sub-steps now and then add a step of their own: 2.8167 s simulated came out 2.8455. The
                // root's clock says so; then it is run again with its moments a fraction of a millisecond earlier)
                foreach (var j in Jitters)
                {
                    jitter = j;
                    if (j > 0f) { ResetState(); calls.AddRange(due); Playing = true; }
                    // (stopped first: a system's duration can only change while it is stopped)
                    Root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    Apply();
                    Root.Simulate(0f, true, true, false);
                    Births();
                    // (its systems are simulated on its built timeline, which an effect that waits holds still or
                    // takes forward at a call: Built; for every other effect that is its own clock)
                    float at = 0f;
                    var todo = Moments(due, t);
                    var queued = new HashSet<int>();
                    foreach (var c in todo) if (c.what.StartsWith("planned:")) queued.Add(int.Parse(c.what.Substring(8)));
                    for (int k = 0; k < todo.Count; k++)
                    {
                        var c = todo[k];
                        float b = Built(c.at);
                        Sim(at, b, false);
                        at = Mathf.Max(at, b);
                        T = c.at;
                        Run(c);
                        // (a call may set a later moment of the effect's own, which was not known before it: a launched
                        // star's landing. It takes its place among the moments still to come)
                        for (int i = 0; i < planned.Count; i++)
                        {
                            if (planned[i].at > t || queued.Contains(i)) continue;
                            queued.Add(i);
                            var late = planned[i];
                            late.what = "planned:" + i;
                            int slot = k + 1;
                            while (slot < todo.Count && todo[slot].at <= late.at) slot++;
                            todo.Insert(slot, late);
                        }
                    }
                    float end = Built(t);
                    Sim(at, end, true);
                    if (end > Root.main.duration || Mathf.Abs(Root.time - (end - jitter)) < 0.002f) break;
                }
                jitter = 0f;
                builtShown = Built(t);
                held = false;
            }
            // (still replaying while it moves to t: a child's Visual Effect is scrubbed there too, not played)
            T = t;
            Advance(t);
            replaying = false;
        }

        // (when its systems start: a simulation that runs across a start lets the particle be born at the start of
        // Unity's own sub-step, up to its step early: a pulse came a frame early in some frames and not in others. So
        // each run of the simulation stops at every start it passes)
        readonly List<float> births = new List<float>();

        void Births()
        {
            births.Clear();
            foreach (var ps in Root.GetComponentsInChildren<ParticleSystem>(true))
            {
                float d = ps.main.startDelay.constant;
                if (d > 0f && !births.Contains(d)) births.Add(d);
            }
            births.Sort();
        }

        void Sim(float from, float to, bool last)
        {
            from = OffGrid(from); to = OffGrid(to);
            foreach (var b0 in births)
            {
                float b = OffGrid(b0);
                if (b <= from + 1e-5f) continue;
                if (b >= to - 1e-5f) break;
                Sim(b - from, false);
                from = b;
            }
            // (Custom Data is worked out at the start of a step, from the age then: the last step is kept to a millisecond)
            if (last && to - from > 0.002f)
            {
                float mid = OffGrid(to - 0.001f);
                Sim(mid - from, false);
                Sim(to - mid, false);
            }
            else Sim(to - from, false);
        }

        // (a simulation whose time adds up to a whole number of Unity's particle steps (Time.maximumParticleDeltaTime,
        // 0.03 s) takes one step more: 2.25 s simulated came out 2.28. Such a moment is taken a fifth of a millisecond earlier)
        static readonly float[] Jitters = { 0f, 0.0004f, 0.0011f, 0.0023f };
        float jitter;

        float OffGrid(float x)
        {
            if (x > 0f) x -= jitter;
            float g = Mathf.Max(Time.maximumParticleDeltaTime, 1e-3f), k = x / g;
            return x > 0f && Mathf.Abs(k - Mathf.Round(k)) < 0.01f ? x - 0.0002f - (k - Mathf.Round(k)) * g : x;
        }

        void Sim(float dt, bool last)
        {
            if (dt <= 0f) return;
            // (a particle born in the last step of a simulation keeps its Custom Data at age 0 until the next update:
            // a millisecond's step after brings it to its age, as a played frame would one frame later)
            // (Custom Data is worked out at the start of a step, from the age then: the last step is kept short)
            if (last && dt > 0.002f)
            {
                Root.Simulate(dt - 0.001f, true, false, false);
                Root.Simulate(0.001f, true, false, false);
            }
            else Root.Simulate(dt, true, false, false);
        }

        // the calls and the built release moments up to t, in order
        List<Call> Moments(List<Call> made, float t)
        {
            var o = new List<Call>();
            foreach (var c in made) if (c.at <= t) o.Add(c);
            for (int i = 0; i < releaseMoments.Count; i++)
            {
                float at = MomentAt(i);
                if (at <= t) o.Add(new Call { at = at, what = "release", v = new Vector4(i, 0, 0, 0) });
            }
            for (int i = 0; i < planned.Count; i++)
                if (planned[i].at <= t) { var c = planned[i]; c.what = "planned:" + i; o.Add(c); }
            o.Sort((a, b) => a.at.CompareTo(b.at));
            return o;
        }

        float MomentAt(int i)
        {
            var l = releaseMoments[i];
            if (l.unlessLooping && looping) return float.PositiveInfinity;
            return l.fromEnd ? Duration - l.at : l.at + (l.at > baseStrike && baseStrike > 0f ? Strike - baseStrike : 0f);
        }

        /// <summary>A gameplay call: done now, and kept so Scrub does it again at the same moment.</summary>
        protected void Do(Call c)
        {
            calls.Add(c);
            Run(c);
        }

        void Run(Call c)
        {
            switch (c.what)
            {
                case "stop":
                    Stopping = true;
                    stopAt = Mathf.Min(Duration, c.at + c.v.x);
                    LetGo(c.at, stopAt - c.at, true, true, null);
                    break;
                case "release":
                {
                    int i = (int)c.v.x;
                    if (!releasesDone.Add(i)) break;
                    var l = releaseMoments[i];
                    LetGo(c.at, l.secs, l.all, l.grounds, l.only.Count > 0 ? l.only : null);
                    break;
                }
                case var w when w.StartsWith("planned:"):
                {
                    int i = int.Parse(w.Substring(8));
                    // (nothing new starts once it is stopped, a showcase's own calls among them: in a replay as in play)
                    if (Stopping) break;
                    if (!plannedDone.Add(i)) break;
                    var p = planned[i];
                    p.at = c.at;
                    OnCall(p);
                    break;
                }
                case "letgo":
                    LetGo(c.at, c.v.x, c.all, c.grounds, null);
                    break;
                case "end":
                    endAt = c.at + c.v.x;
                    LetGo(c.at, c.v.x, c.all, c.grounds, null);
                    break;
                default:
                    OnCall(c);
                    break;
            }
        }

        /// <summary>From an effect's own call: it ends at t (what shows is left to the call).</summary>
        protected void EndAtTime(float t) => endAt = t;

        /// <summary>From an effect's own call: as Stop(secs) from at, everything fading and the effect
        /// ending then, the effects it would still start not started.</summary>
        protected void StopFrom(float at, float secs)
        {
            Stopping = true;
            stopAt = Mathf.Min(Duration, at + Mathf.Max(secs, 0f));
            LetGo(at, stopAt - at, true, true, null);
        }

        /// <summary>From an effect's own call (a shield breaking): what shows by itself lets go over secs, and the effect
        /// ends then (grounds: its grounds and warnings go out too).</summary>
        protected void LetGoAndEnd(float from, float secs, bool grounds, List<ParticleSystem> only = null)
        {
            endAt = from + secs;
            LetGo(from, secs, only != null, grounds, only);
        }

        /// <summary>An effect's own call made again (Hit, Shatter, Trigger, Launch): what it shows.</summary>
        protected virtual void OnCall(Call c) { }
        /// <summary>A fresh play: an effect's own state back to the start.</summary>
        protected virtual void OnReset() { }

        /// <summary>Ends it over secs from now, its grounds going out their own way: the effects that last until
        /// stopped end this way.</summary>
        protected void EndOver(float secs, bool all, bool grounds)
        {
            if (!Playing || Stopping || endAt >= 0f) return;
            Do(new Call { at = T, what = "end", v = new Vector4(secs, 0, 0, 0), all = all, grounds = grounds });
        }

        // ---- letting go: particles stop and fade with the lights, grounds and warnings go out

        void LetGo(float from, float secs, bool all, bool grounds, List<ParticleSystem> only)
        {
            secs = Mathf.Max(secs, 0.01f);
            letAny = true;
            if (all) letAll = true;
            if (letFrom < 0f || from + secs < letFrom + letSecs)
            {
                float k = LetGoAt(from);
                letFrom = k < 1f ? from - (1f - k) * secs / Mathf.Max(k, 0.01f) : from;
                letSecs = from + secs - letFrom;
            }
            foreach (var p in parts)
            {
                if (!p.system) continue;
                if (only != null && !only.Contains(p.system)) continue;
                bool emitterLike = p.kind == Kind.Emitter;
                if (!IsVfx && (Stopping || all || emitterLike || only != null))
                    foreach (var ps in p.system.GetComponentsInChildren<ParticleSystem>(true))
                        if (!ps.GetComponent<StormFx>() || ps.gameObject == gameObject) ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                var r = p.system.GetComponent<ParticleSystemRenderer>();
                if (p.kind == Kind.Ground) { if (grounds) EndGround(p.system, secs); continue; }
                if (p.kind == Kind.Mark) { if (grounds) foreach (var mr in p.system.GetComponentsInChildren<ParticleSystemRenderer>()) let.Add(mr); continue; }
                if (r && (all || emitterLike || only != null)) let.Add(r);
            }
            // (the effects it started stop too; the ones still to come never start: stopped before their moment)
            if (all) foreach (var c in children) if (On(c) && c.fx.Playing) { c.fx.T = ChildClock(c); c.fx.Stop(secs); }
#if STORM_LIGHT_VFX
            if (IsVfx)
            {
                if (all) Ve.Stop();
                else Ve.SendEvent("LetGo");
                if (grounds && Ve.HasFloat("EndAt")) { Ve.SetFloat("EndAt", from); Ve.SetFloat("EndSecs", secs); }
            }
#endif
        }

        /// <summary>A ground already laid goes out over secs, its own way (its end comes sooner); one still to come is not
        /// touched.</summary>
        static void EndGround(ParticleSystem ps, float secs)
        {
            var arr = new ParticleSystem.Particle[Mathf.Max(ps.particleCount, 1)];
            int n = ps.GetParticles(arr);
            for (int i = 0; i < n; i++)
            {
                float age = arr[i].startLifetime - arr[i].remainingLifetime;
                if (arr[i].remainingLifetime <= secs) continue;
                arr[i].remainingLifetime = secs;
                arr[i].startLifetime = age + secs;
            }
            ps.SetParticles(arr, n);
        }

        /// <summary>How much is left of what was let go at t (1 when nothing was).</summary>
        public float LetGoAt(float t) => letFrom < 0f ? 1f : 1f - Ramp(t, letFrom, letFrom + letSecs);

        // ---- the clock

        protected virtual void Update()
        {
            if (Driven || !Application.isPlaying) return;
            if (!Playing)
            {
                if (looping) { rest -= Time.deltaTime; if (rest <= 0f) Play(); }
                return;
            }
            float t = T + Time.deltaTime;
            if (exactClock && !IsVfx) Scrub(t);
            else
            {
                // (the built release moments that have come)
                for (int i = 0; i < releaseMoments.Count; i++)
                    if (!releasesDone.Contains(i) && MomentAt(i) <= t) { T = MomentAt(i); Run(new Call { at = T, what = "release", v = new Vector4(i, 0, 0, 0) }); }
                for (int i = 0; i < planned.Count; i++)
                    if (!plannedDone.Contains(i) && !Stopping && planned[i].at <= t) { T = planned[i].at; Run(new Call { at = T, what = "planned:" + i }); }
                T = t;
                if (Waits && !IsVfx) Follow(t, Time.deltaTime);
                Advance(t);
            }
            if (Done)
            {
                Playing = false;
                rest = 0.6f;
                foreach (var l in GetComponentsInChildren<Light>()) l.intensity = 0f;
                if (!looping && destroyWhenDone) Destroy(gameObject);
                // (kept: nothing of it stays behind, a stone that could not fade among it)
                else if (!looping && !IsVfx && Root) Root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>Moves it to t: lights, fades, colours, its children's clocks (the particles run by themselves).</summary>
        void Advance(float t)
        {
            T = t;
            Tick(t);
            OwnClocks(t);
            if (IsVfx || tint != shownTint || core != shownCore || accent != shownAccent || shade != shownShade || brightness != shownBrightness || transform.rotation != shownRotation || let.Count > 0 || PushEveryFrame || CirclesChanged())
                Push(t);
            Lights(t);
            foreach (var c in children)
            {
                if (!On(c)) continue;
                float ct = ChildClock(c);
#if STORM_LIGHT_VFX
                if (IsVfx && !c.fx.IsVfx)
                {
                    // (a child of mesh particles under a Visual Effect, the VFX version's Living Parts: it runs its own
                    // Particle Systems on this one's clock, scrubbed with it)
                    if (replaying || exactClock) { c.fx.Scrub(Mathf.Max(ct, 0f)); continue; }
                    if (childStarted.Add(c.fx)) c.fx.Play();
                    c.fx.Advance(Mathf.Max(ct, 0f));
                    continue;
                }
                if (IsVfx)
                {
                    // (a child's Visual Effect runs on this one's time, its spawns held back by its Delay; its own
                    // clock, lights and calls are the child's)
                    // (scrubbed: it moves to its clock itself, its own children with it; advancing it again outside the
                    // replay started its children afresh)
                    if (replaying || exactClock) { c.fx.ScrubShifted(ct); continue; }
                    if (childStarted.Add(c.fx)) c.fx.PlayDriven();
                    c.fx.Advance(ct);
                    continue;
                }
#endif
                if (ct >= 0f) c.fx.Advance(ct);
                else c.fx.Lights(-1f);
            }
        }

        /// <summary>A child effect in use (one of several versions a parent holds is switched off: its GameObject inactive).</summary>
        protected static bool On(ChildFx c) => c.fx && c.fx.gameObject.activeSelf;

        float ChildClock(ChildFx c) => T - (c.when + (c.atStrike ? Strike : 0f));

        /// <summary>When a child effect starts on this one's clock.</summary>
        protected float ChildWhen(StormFx fx)
        {
            foreach (var c in children) if (c.fx == fx) return c.when + (c.atStrike ? Strike : 0f);
            return 0f;
        }

        void PlayDriven()
        {
            Reset();
            Playing = true;
            Apply();
            T = 0f;
#if STORM_LIGHT_VFX
            if (IsVfx) PlayVfx();
#endif
        }

        /// <summary>Each frame, an effect's own moving values (an aimed ray's flicker, a shield's hits).</summary>
        protected virtual void Tick(float t) { }

        // ---- clocks of an effect's own

        /// <summary>The clock of the parts marked Own Clock at the effect's moment t (Time Stop: time slows, stands and
        /// rushes on for what the dome has caught). Seconds since the effect began.</summary>
        protected virtual float OwnClock(float t) => t;

        // (parts on a clock of their own are simulated from their start to it at every step, in play and in Scrub alike:
        // the same picture however the moment was reached. The root's simulation has moved them with the rest first.)
        void OwnClocks(float t)
        {
            if (IsVfx) return;
            foreach (var p in parts)
            {
                if (!p.ownClock || !p.system) continue;
                p.system.Simulate(Mathf.Max(OwnClock(t), 0f), true, true, false);
            }
        }

        /// <summary>True for an effect whose built timeline does not simply run with its clock (a trap that lies armed
        /// until it is set off): see Built.</summary>
        protected virtual bool Waits => false;

        /// <summary>For an effect that waits: the moment of its built timeline that shows at its own moment t. It must
        /// never run backward. Where it stands still the effect's Particle Systems are held as they are; where it
        /// jumps forward (set off before its built moment) they are taken there at once.</summary>
        protected virtual float Built(float t) => t;

        // (in play the systems run on Unity's time by themselves: held when the built timeline stands, started again
        // when it runs on, and simulated forward when it has jumped)
        void Follow(float t, float dt)
        {
            float want = Built(t);
            if (want <= builtShown + 1e-5f)
            {
                if (!held)
                {
                    foreach (var ps in Root.GetComponentsInChildren<ParticleSystem>(true))
                        if (ps.isPlaying) ps.Pause(false);
                    held = true;
                }
                return;
            }
            float jump = want - builtShown - dt;
            if (held || jump > 1e-3f)
            {
                // (Simulate leaves every system paused; those are started again, a system that had ended is not)
                if (jump > 1e-3f) Root.Simulate(jump, true, false, false);
                foreach (var ps in Root.GetComponentsInChildren<ParticleSystem>(true))
                    if (ps.isPaused) ps.Play(false);
                held = false;
            }
            // (they run on by a whole frame whatever is asked: where they really stand, so a hold that began mid-frame
            // is counted from there)
            builtShown = Mathf.Max(want, builtShown + dt);
        }
        /// <summary>An effect's own values set on its parts every frame (property blocks).</summary>
        protected virtual bool PushEveryFrame => false;
        protected virtual void Extra(Renderer r, MaterialPropertyBlock b, float t) { }
        // (for the VFX version's Living Parts: the effect they belong to sets their per-frame values)
        internal void ExtraFrom(Renderer r, MaterialPropertyBlock b, float t) => Extra(r, b, t);
        internal bool PushesEveryFrame => PushEveryFrame;

        // ---- gameplay values and colours

        /// <summary>Moves the parts to the gameplay values (strike, radius) and the colours to every part.</summary>
        public void Apply() => ApplyShifted(0f);

        void ApplyShifted(float by)
        {
            shift = by;
            Layout();
            float strike = Strike, k = baseRadius > 0f ? Radius / baseRadius : 1f;
            if (IsVfx)
            {
#if STORM_LIGHT_VFX
                var v = Ve;
                if (v.HasFloat("WindUp")) v.SetFloat("WindUp", strike);
                if (v.HasFloat("Delay")) v.SetFloat("Delay", vfxDelay);
                if (v.HasFloat("Radius")) v.SetFloat("Radius", Radius);
                // (the radius scales the whole effect: its systems run in the GameObject's space)
                if (!scaled) { baseScale = transform.localScale; scaled = true; }
                if (!v.HasFloat("Radius")) transform.localScale = baseScale * k;
                VfxValues(v);
#endif
            }
            else
            {
                foreach (var p in parts)
                {
                    if (!p.system) continue;
                    // (with the systems under it: a mark's see-through outline)
                    foreach (var ps in p.system.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        if (ps.GetComponent<StormFx>() && ps.gameObject != gameObject) continue;
                        var main = ps.main;
                        if (p.timing == Timing.AtStrike) main.startDelay = Mathf.Max(0f, strike + p.offset) + by;
                        else if (p.timing == Timing.Stretch)
                        {
                            main.startDelay = strike * p.scale + by;
                            main.duration = Mathf.Max(strike * p.span, 0.02f);
                        }
                        else
                        {
                            main.startDelay = p.delay + by;
                            if (p.timing == Timing.WindUp)
                            {
                                float life = Mathf.Max(0.02f, strike * p.scale + p.offset);
                                main.startLifetime = life;
                                main.duration = life;
                            }
                        }
                    }
                    var tr = p.system.transform;
                    if (p.radius == ScaleWith.Flat) tr.localScale = new Vector3(k, 1f, k);
                    else if (p.radius == ScaleWith.Uniform) tr.localScale = Vector3.one * k;
                }
            }
            foreach (var f in flashes) if (f.light) f.light.range = f.range * k;
#if STORM_LIGHT_VFX
            // (the versions a holder keeps switched off take its colours too: switched on later, they show them)
            if (IsVfx)
                foreach (var c in children)
                    if (c.fx && !On(c))
                        foreach (var d in c.fx.GetComponentsInChildren<StormFx>(true))   // (and what they hold)
                        {
                            d.tint = tint; d.core = core; d.accent = accent; d.shade = shade; d.brightness = brightness;
                            d.Recolour();
                        }
#endif
            foreach (var c in children)
                if (On(c))
                {
                    c.fx.tint = tint; c.fx.core = core; c.fx.accent = accent; c.fx.shade = shade; c.fx.brightness = brightness;
                    c.fx.Driven = true;
                    float when = by + c.when + (c.atStrike ? strike : 0f);
#if STORM_LIGHT_VFX
                    if (IsVfx) c.fx.vfxDelay = when;
#endif
                    c.fx.ApplyShifted(IsVfx ? 0f : when);
                }
            Push(0f);
        }

        /// <summary>An effect that lays its parts out from its settings (where its children stand, how its parts are
        /// aimed) does it here, before the timing is applied.</summary>
        protected virtual void Layout() { }
#if STORM_LIGHT_VFX
        /// <summary>An effect's own exposed values for its Visual Effect.</summary>
        protected virtual void VfxValues(VisualEffect v) { }
#endif

        /// <summary>Its colours and brightness to everything it made, at once (also done by itself when they change).</summary>
        public void Recolour() => Push(T);

        void Push(float t)
        {
            shownTint = tint; shownCore = core; shownAccent = accent; shownShade = shade; shownBrightness = brightness; shownRotation = transform.rotation;
            var circles = circlesShown = Circles;
            float k = LetGoAt(t);
#if STORM_LIGHT_VFX
            if (IsVfx)
            {
                var v = Ve;
                // (VFX Graph takes colours as they are: linear, as a material's are once Unity has converted them)
                if (v.HasVector4("Tint")) v.SetVector4("Tint", tint.linear);
                if (v.HasVector4("Core")) v.SetVector4("Core", core.linear);
                if (v.HasVector4("Accent")) v.SetVector4("Accent", accent.linear);
                if (v.HasVector4("Scar")) v.SetVector4("Scar", Color.Lerp(tint, core, 0.3f).linear);
                if (v.HasVector4("Shade")) v.SetVector4("Shade", shade.linear);
                if (v.HasVector4("Dark")) v.SetVector4("Dark", Dark.linear);
                if (v.HasFloat("Brightness")) v.SetFloat("Brightness", brightness);
                if (v.HasFloat("Fade")) v.SetFloat("Fade", letAll ? k : 1f);
                if (v.HasFloat("FadeLoose")) v.SetFloat("FadeLoose", letAny ? k : 1f);
                if (v.HasFloat("Now")) v.SetFloat("Now", t);
                VfxValues(v);
                CircleVfx(v, circles);
                foreach (var f in flashes) if (f.light) f.light.color = tint * f.mix.x + core * f.mix.y + accent * f.mix.z;
                return;
            }
#endif
            block ??= new MaterialPropertyBlock();
            var dark = Dark;
            foreach (var r in GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var m = r.sharedMaterial;
                if (!m) continue;
                var owner = r.GetComponentInParent<StormFx>();
                if (owner != this) continue;   // (a child effect colours its own)
                r.GetPropertyBlock(block);
                // (a warning or ground on the floor: drawn with its shipped material or the tuned twin, as the circles say)
                m = CirclePart(r, m, block, circles);
                // (its parts' moves and turns are in its own space: how it stands in the world now)
                var q = transform.rotation;
                block.SetVector("_FxQuat", new Vector4(q.x, q.y, q.z, q.w));
                block.SetFloat("_FloorY", transform.position.y);
                // (parts laid out in the effect's own space from a timeline (lightning, streams, circles, trails): the radius
                // spreads them about the effect's origin as it spreads the rest, and they stand where that origin is, however
                // their particle stands: Shaders/Include/SLPTurn.hlsl, FxScaled)
                bool lanes = m.HasProperty("_Lanes"), path = m.HasProperty("_Path");
                if (lanes || path)
                {
                    var sc = ScaleOf(r);
                    block.SetVector("_FxScale", new Vector4(sc.x, sc.y, sc.z, 1f));
                    // (a part an effect turns about a point of its own (TurnAbout: a blow's lightning) keeps the offset it was built with)
                    if (r.transform.localRotation == Quaternion.identity)
                    {
                        var off = Quaternion.Inverse(q) * (transform.position - r.transform.position);
                        if (lanes) block.SetVector("_FxOffset", new Vector4(off.x, off.y, off.z, m.GetVector("_FxOffset").w));
                        if (path && m.HasProperty("_PathOffset")) block.SetVector("_PathOffset", new Vector4(off.x, off.y, off.z, m.GetVector("_PathOffset").w));
                    }
                }
                if (m.HasProperty("_Intensity"))
                {
                    if (!intensities.TryGetValue(r, out float baseI)) intensities[r] = baseI = m.GetFloat("_Intensity");
                    // (let go, a part whose shader has no fade of its own goes out by its brightness: trails, the shards
                    // and runes thrown as particles (additive: nothing is left of them at 0), a stone's glow. The stone
                    // itself is lit rock and cannot fade: it is gone when the effect is)
                    float left = !m.HasProperty("_Fade") && let.Contains(r) ? k : 1f;
                    block.SetFloat("_Intensity", baseI * brightness * left);
                    // (a part in the accent, or between the two, keeps to it when the effect is recoloured)
                    var mix = AccentOf(r);
                    block.SetColor("_Tint", Mixed(mix.x, mix.y));
                    block.SetColor("_Core", core);
                    // (shaders that mix the two themselves, part by part: lightning (the gold accent), streams of wind (the
                    // pale blue-white), folded sprites)
                    if (m.HasProperty("_Second")) block.SetColor("_Second", mix.z > 0f ? Pale : accent);
                    if (m.HasProperty("_Shade")) block.SetColor("_Shade", shade);
                }
                if (m.HasProperty("c_core"))
                {
                    // (a ground or a warning keeps the shades of the tint and core it was built in: Static Field's mark is a
                    // darker blue, Tempest's scars a cooler heart, ground broken open by a blow dim stone; recoloured, each
                    // takes the new colours in the same shade)
                    block.SetColor("c_core", Shade(m.GetColor("c_core"), core, baseCore));
                    block.SetColor("c_body", Shade(m.GetColor("c_body"), tint, baseTint));
                    block.SetColor("c_accent", Shade(m.GetColor("c_accent"), Color.Lerp(tint, core, 0.3f), Color.Lerp(baseTint, baseCore, 0.3f)));
                    var cd = m.GetColor("c_dark");
                    var sd = Shade(cd, tint, baseTint);
                    block.SetColor("c_dark", new Color(sd.r, sd.g, sd.b, cd.a));
                }
                // (a warning's body, in the shade of the tint it was built in: Static Field's mark is a darker blue)
                if (m.HasProperty("_Colour")) block.SetColor("_Colour", Shade(m.GetColor("_Colour"), tint, baseTint));
                // (parts laid out by a timeline texture follow a strike that was moved: Shaders/Include/SLPLanes.hlsl)
                if (m.HasProperty("_StrikeNow")) block.SetFloat("_StrikeNow", Strike);
                // (let go, lightning goes in the first third of it, a tenth of a second at most (streams of wind fall as the rest): a lasting zone's beat
                // that had just begun must not crackle on while the rest dies down)
                if (m.HasProperty("_Fade")) block.SetFloat("_Fade", let.Contains(r) ? (m.shader.name.EndsWith("Mark") || m.shader.name.EndsWith("Mark Through") ? 1f - Ramp(t, letFrom, letFrom + 0.2f)
                    : lanes && letAll && m.shader.name.EndsWith("/Arc") ? 1f - Ramp(t, letFrom, letFrom + Mathf.Min(letSecs * 0.3f, 0.1f)) : k) : 1f);
                Extra(r, block, t);
                r.SetPropertyBlock(block);
            }
            foreach (var f in flashes) if (f.light) f.light.color = tint * f.mix.x + core * f.mix.y + accent * f.mix.z;
        }

        /// <summary>Each part's colour shares (accent, core, a pale second), by its renderer.</summary>
        Vector3 AccentOf(Renderer r)
        {
            if (accents == null)
            {
                accents = new Dictionary<Renderer, Vector3>();
                foreach (var p in parts) if (p.system && (p.accent > 0f || p.core > 0f || p.secondPale)) accents[p.system.GetComponent<ParticleSystemRenderer>()] = new Vector3(p.accent, p.core, p.secondPale ? 1f : 0f);
            }
            return accents.TryGetValue(r, out var a) ? a : Vector3.zero;
        }

        /// <summary>A built colour in the shade it had of its built base, taken over to the base now (alpha kept).</summary>
        static Color Shade(Color built, Color now, Color was)
        {
            float R(float b, float n, float w) => w > 1e-3f ? b * n / w : n;
            return new Color(R(built.r, now.r, was.r), R(built.g, now.g, was.g), R(built.b, now.b, was.b), built.a);
        }

        /// <summary>How a part laid out from a timeline is spread now: by the radius as its part says (Flat on the ground,
        /// Uniform every way), and by however the effect itself is scaled.</summary>
        Vector3 ScaleOf(Renderer r)
        {
            float k = baseRadius > 0f ? Radius / baseRadius : 1f, root = transform.lossyScale.x;
            foreach (var p in parts)
            {
                if (!p.system || p.system.gameObject != r.gameObject) continue;
                if (p.radius == ScaleWith.Flat) return new Vector3(k, 1f, k) * root;
                if (p.radius == ScaleWith.Uniform) return Vector3.one * k * root;
                break;
            }
            return Vector3.one * root;
        }

        /// <summary>A part's colour: the tint toward the accent by accentShare, then toward the core by coreShare.</summary>
        public Color Mixed(float accentShare, float coreShare)
        {
            var c = accentShare > 0f ? Color.Lerp(tint, accent, accentShare) : tint;
            return coreShare > 0f ? Color.Lerp(c, core, coreShare) : c;
        }

        /// <summary>The storm's pale blue-white between its tint and its core: wind's colour, and the scars' on the floor.</summary>
        public Color Pale => Color.Lerp(tint, core, 0.55f);

        // (lightning does not burn the floor black: a faint cool shade)
        public Color Dark => new Color(tint.r * 0.3f, tint.g * 0.3f, tint.b * 0.4f, 0.2f);

        void Lights(float t)
        {
            float strike = Strike, k = LetGoAt(t);
            // (the flashes were built on the built timeline: an effect that waits reads them there)
            if (t >= 0f && Waits) t = Built(t);
            foreach (var f in flashes)
            {
                if (!f.light) continue;
                float at = f.at + (f.atStrike ? strike : 0f);
                if (!string.IsNullOrEmpty(f.key)) at = litAt.TryGetValue(f.key, out var w) ? w + f.at : float.PositiveInfinity;
                float e = t < 0f ? 0f : f.energy * Pulse(t, at, f.attackIsWindUp ? strike : f.attack, f.hold, f.release) * brightness;
                if (f.curve != null && f.curve.length > 0)
                {
                    float tc = f.loopPeriod > 0f && t > f.loopFrom ? f.loopFrom + Mathf.Repeat(t - f.loopFrom, f.loopPeriod) : t;
                    e = t < 0f ? 0f : f.energy * f.curve.Evaluate(tc) * brightness;
                }
                // (lights lit by a call after the letting go are not let go with it)
                if (string.IsNullOrEmpty(f.key) || at < letFrom) e *= k;
                f.light.intensity = e;
                if (f.pathX != null && f.pathX.length > 0) f.light.transform.localPosition = new Vector3(f.pathX.Evaluate(t), f.pathY.Evaluate(t), f.pathZ.Evaluate(t));
            }
        }

        // ---- calls of the effects (Hit, Shatter, Trigger, Launch)

        /// <summary>Shows the event parts of a call (key), from now; position: where they start, in the effect's space.</summary>
        protected void Show(string key, Vector3? position = null)
        {
            litAt[key] = T;
#if STORM_LIGHT_VFX
            if (IsVfx)
            {
                if (position.HasValue)
                {
                    var a = Ve.CreateVFXEventAttribute();
                    a.SetVector3("position", position.Value);
                    Ve.SendEvent(key, a);
                }
                else Ve.SendEvent(key);
                return;
            }
#endif
            foreach (var p in parts)
            {
                if (p.kind != Kind.Event || p.key != key || !p.system) continue;
                foreach (var ps in p.system.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (position.HasValue)
                    {
                        var e = new ParticleSystem.EmitParams { position = position.Value, applyShapeToPosition = true };
                        ps.Emit(e, p.count);
                    }
                    else ps.Emit(p.count);
                }
            }
        }

        protected float Since(string key) => litAt.TryGetValue(key, out var at) ? T - at : -1f;

        /// <summary>Shows one event part by itself, from now (a part the effect has just placed or turned for this call:
        /// the lightning of one blow). What it still showed of an earlier call is gone.</summary>
        protected void ShowPart(ParticleSystem ps, int count = 1)
        {
            if (!ps || IsVfx) return;
            ps.Clear(false);
            ps.Emit(count);
        }

        /// <summary>Turns a part about a point of the effect's space (pivot) from where it was built (home): what it draws
        /// is turned with it, when its renderer is told so in Extra (OwnTurn).</summary>
        protected static void TurnAbout(ParticleSystem ps, Vector3 home, Vector3 pivot, Quaternion turn)
        {
            if (!ps) return;
            ps.transform.localRotation = turn;
            ps.transform.localPosition = pivot + turn * (home - pivot);
        }

        /// <summary>In Extra, for a part laid out by a timeline texture that the effect has turned (TurnAbout): its moves and
        /// turns are in its own space, which is how that part stands now, not how the effect does.</summary>
        protected static void OwnTurn(Renderer r, MaterialPropertyBlock b)
        {
            var q = r.transform.rotation;
            b.SetVector("_FxQuat", new Vector4(q.x, q.y, q.z, q.w));
        }

        /// <summary>A small timeline texture an effect writes itself while it plays, in place of the one its part was
        /// built with (stars that fly where the game sends them): columns samples, rows lanes of four numbers, as
        /// Shaders/Include/SLPLanes.hlsl reads them. Never saved; the effect destroys it with itself (Drop).</summary>
        protected static Texture2D NewLanes(int columns, int rows)
        {
            return new Texture2D(Mathf.Max(columns, 2), Mathf.Max(rows, 1), TextureFormat.RGBAFloat, false, true)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        }

        protected static void Drop(Object made)
        {
            if (!made) return;
            if (Application.isPlaying) Destroy(made); else DestroyImmediate(made);
        }

        // ---- moments on a film's frames

        /// <summary>For films and frame-exact previews only (the pack's own films are compared frame by frame with the
        /// original's, which runs on frames): with a frame length here, the moments an effect works out itself (a demo's
        /// blows, a launched star's landing) fall on the first frame at or after them, the frames at (n - 1/2) x length.
        /// 0, as it ships: exact.</summary>
        public static float FrameLength = 0f;

        /// <summary>The moment when, on the first frame at or after it (see FrameLength; without one: when itself).</summary>
        public static float Framed(float when)
        {
            if (FrameLength <= 0f) return when;
            float n = Mathf.Ceil(when / FrameLength + 0.5f - 1e-4f);
            return Mathf.Max(when, (n - 0.5f) * FrameLength);
        }

        // ---- the VFX Graph version
#if STORM_LIGHT_VFX
        void PlayVfx()
        {
            var v = Ve;
            v.pause = false;
            v.Reinit();
            if (v.HasFloat("EndAt")) v.SetFloat("EndAt", 1e9f);
            if (v.HasFloat("Fade")) v.SetFloat("Fade", 1f);
        }

        // (a child effect's Visual Effect: started with its parent, its spawns held back by Delay)
        float vfxDelay;

        internal void ScrubShifted(float t)
        {
            var due = new List<Call>(calls);
            due.Sort((a, b) => a.at.CompareTo(b.at));
            ResetState();
            // (the calls made since Play() are kept: a later Scrub makes them again too)
            calls.AddRange(due);
            Playing = true;
            replaying = true;
            ScrubVfx(t, due);
            // (its own children too, on its clock)
            Advance(t);
            replaying = false;
        }

        void ScrubVfx(float t, List<Call> due)
        {
            Apply();
            var v = Ve;
            v.Reinit();
            v.pause = true;
            if (v.HasFloat("EndAt")) v.SetFloat("EndAt", 1e9f);
            int done = 0;
            foreach (var c in Moments(due, t))
            {
                int n = Mathf.RoundToInt((c.at + vfxDelay) / VfxStep) - done;
                if (n > 0) { v.Simulate(VfxStep, (uint)n); done += n; }
                T = c.at;
                Run(c);
                // (what the call set, exposed values among them, before the graph runs on)
                Push(c.at);
            }
            int rest = Mathf.RoundToInt((t + vfxDelay) / VfxStep) - done;
            if (rest > 0) v.Simulate(VfxStep, (uint)rest);
            T = t;
        }
#endif

        // ---- helpers: timing functions (ramps, pulses, easing)

        public static float Ramp(float x, float a, float b) => Mathf.Clamp01((x - a) / Mathf.Max(b - a, 0.0001f));

        public static float Pulse(float x, float at, float attack, float hold, float release)
        {
            if (x < at) return 0f;
            if (x < at + attack) return Ramp(x, at, at + attack);
            if (x < at + attack + hold) return 1f;
            return 1f - Ramp(x, at + attack + hold, at + attack + hold + release);
        }

        public static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }
    }
}
