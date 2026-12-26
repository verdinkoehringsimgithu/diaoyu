using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        sealed class Act
        {
            public int id, level;
            public float start, end, beat, phase;
            public float Phase(float time)
            {
                // Keep the wide shot through the impact without extending the gift or the fishing pause.
                float finish = id == 7 && level >= 3 ? end - .82f : end;
                return Mathf.Lerp(phase, 1f, Mathf.InverseLerp(start, finish, time));
            }
            public Transform root;
            public string target;
            public bool fired, landed;
            public int variant;
            public Transform box;
            public Vector3 boxScale;
            public Mesh skin;
            public Vector3[] rest, vertices;
            public Transform[] bones;
            public Transform[] props;
            public Transform[] fish;
            public LineRenderer[] strings, weave;
            public List<Transform> parts = new List<Transform>();
            public Transform Add(Transform p) { parts.Add(p); return p; }
        }

        readonly Act[] shows = new Act[11];
        readonly Dictionary<int, Material> palette = new Dictionary<int, Material>();
        bool stowed;
        Renderer[] hiddenHost;
        float orbit, skyLift;
        public bool InFlight => orbit > .2f;
        const int Gold = 0xffb133, Pink = 0xff3382, Ice = 0x51dffd, Dark = 0x221732, White = 0xfff7db, Green = 0x58dc45, Red = 0xf33430;

        Material Paint(int code)
        {
            if (palette.TryGetValue(code, out var mat)) return mat;
            mat = new Material(gifts[3].model.GetComponentInChildren<Renderer>().sharedMaterial);
            var c = new Color((code >> 16) / 255f, ((code >> 8) & 255) / 255f, (code & 255) / 255f);
            mat.SetColor("_Tint", c);
            mat.SetColor("_Emission", c.linear * ((code == Ice || code == Gold || code == Pink) ? .53f : .17f));
            mat.SetFloat("_Edge", .04f);
            palette.Add(code, mat);
            return mat;
        }

        void ReleaseColors()
        {
            foreach (var m in palette.Values) if (m) Destroy(m);
            palette.Clear();
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Node(Transform parent, string name)
        {
            var tr = new GameObject(name).transform;
            tr.SetParent(parent, false);
            return tr;
        }

        Transform Prop(Transform parent, GameObject prefab, float size)
        {
            if (!prefab) prefab = koi ? koi : carp;
            var tr = Instantiate(prefab, parent).transform;
            tr.localScale = Vector3.one * size;
            return tr;
        }

        Transform CreatureProp(Transform parent, string creatureKey, float size)
        {
            var pf = fx != null ? fx.GetCreaturePrefab(creatureKey) : (koi ? koi : carp);
            return Prop(parent, pf, size);
        }

        LineRenderer Loop(Transform parent, float radius, int color, float width)
        {
            var l = LakeEffects.Ribbon("光环", parent, lineMaterial, Paint(color).GetColor("_Tint"), width, 41);
            l.useWorldSpace = false;
            for (int j = 0; j <= 40; j++) l.SetPosition(j, V(Cos(j * PI / 20), Sin(j * PI / 20), 0) * radius);
            return l;
        }

        float Length(int id, int level)
        {
            switch (id)
            {
                case GreenWand: return 3.5f;
                case 1: return 3f;
                case 2: return 4f;
                case 4: return BatteryDrainSeconds;
                case 5: return BombSpaceSeconds;
                case Mirror: return 5.5f;
                case 6: return 12f;
                case 7: return BombSpaceSeconds;
                default: return FixedDonutSeconds;
            }
        }

        float ShowLength(int id) => Length(id, 2);

        void StartShow(int id, int tier, float duration, string sender = null)
        {
            var a = shows[id];
            if (a != null && a.end > t && a.level >= tier && sender == null && id != Mirror)
            {
                a.phase = a.Phase(t);
                if (id == 7 && a.phase >= 1f)
                {
                    a.phase = 0f;
                    a.landed = false;
                }
                a.start = t;
                a.end = (id == 6 || id == 7) ? t + duration : Max(a.end, t + duration);
                return;
            }
            EndShow(id);
            a = shows[id] = new Act { id = id, level = tier, start = t, end = t + duration, target = sender, root = Node(transform, Gift(id==9 ? 6 : id).title + " · " + tier) };
            switch (id)
            {
                case 9: BuildDrop(a); break;
                case 1: BuildSpell(a); break;
                case 2: BuildPower(a); break;
                case Mirror: BuildMirror(a); break;
                case GreenWand: BuildFrog(a); break;
                case 4: BuildPump(a); break;
                case 5: BuildBlast(a); break;

                case 7: BuildRocket(a); break;
            }
            a.root.gameObject.SetActive(false);
        }

        void EndShow(int id)
        {
            var a = shows[id]; if (a == null) return;
            if (a.skin) Destroy(a.skin);
            if (a.root) { a.root.gameObject.SetActive(false); Destroy(a.root.gameObject); }
            shows[id] = null;
            if(id==GreenWand)foreach(int key in PreyIds)Shader.SetGlobalVector(key,Vector4.zero);
            if(id==2 && host)host.WhaleThread=null;
            if (id == 1 || id==9 || id==GreenWand) RevealHost();
            if(id==9 && host && host.rig) host.rig.localScale=a.boxScale;
            if (id==9 && seats!=null && seats.Length>1 && seats[1]) RestoreBoats();
            if((id==1 || id==2) && a.box) a.box.localScale=a.boxScale;
            if(id==9 || id==Mirror || id==4) Shader.SetGlobalFloat("_QLShowNight",0f);
            if (id == 9 || id==4) Shader.SetGlobalFloat("_QLDrain", 0);
            if (id == 7) { SetFleetHidden(false); orbit = skyLift = 0; Shader.SetGlobalFloat("_QLSpace", 0); }
        }

        void RevealHost()
        {
            if (hiddenHost != null)
            {
                foreach (var r in hiddenHost) if (r) r.forceRenderingOff = false;
                hiddenHost = null;
            }
        }

        void ClearShows()
        {
            waiting.Clear(); performing=0; resumeAt=0; curtain=blastAt=rainUntil=goldAuraEnd=drain=jet=spin=0;
            for (int i = 0; i < shows.Length; i++) EndShow(i);
            stowed = false; RestoreLake();
            if (seats != null && seats.Length > 0 && host && host.rig) {host.GiftPose=0;host.Stow(false);}
        }

        void RunShows()
        {
            for (int i = 0; i < shows.Length; i++) if (shows[i] != null && t >= shows[i].end) EndShow(i);
            if (spin > t || jet > t || t < bang) RevealHost();

            bool stow = Interrupted;
            if (stow != stowed) { host.Stow(stow); stowed = stow; }

            for (int i = 0; i < shows.Length; i++)
            {
                var a = shows[i]; if (a == null) continue;
                float u = a.Phase(t);
                bool hide = (i == 1 || i == 2) && (spin > t || jet > t || t < bang);
                a.root.gameObject.SetActive(!hide);
                if (hide) continue;
                float fade = Blend(0, .10f, u) * Blend(1, .88f, u);
                switch (i)
                {
                    case 9: Drop(a,u,fade); break;
                    case 1: Spell(a, u, fade); break;
                    case 2: Power(a, u, fade); break;
                    case Mirror: Reflect(a, u, fade); break;
                    case GreenWand: FrogSnack(a,u); break;
                    case 4: Pump(a,u); break;
                    case 5: Blast(a, u, fade); break;

                    case 7: Rocket(a, u, fade); break;
                }
            }
        }

        float boatDrop;
        void RestoreLake()
        {
            if (boatDrop <= 0) return;
            for (int j = 1; j < seats.Length; j++) if (seats[j]) seats[j].transform.position += Vector3.up * boatDrop;
            boatDrop = 0;
        }

        void FlightCamera()
        {
            if (skyLift <= 0) return;
            main.transform.position += V(0, skyLift, 0);
        }
    }
}
