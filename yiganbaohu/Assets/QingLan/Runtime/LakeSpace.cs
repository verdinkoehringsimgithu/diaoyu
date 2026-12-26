using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        Transform cachedDragonHead;
        readonly Transform[] cachedDragonSegs = new Transform[52];

        void CacheDragonSegments(Transform dragonRoot)
        {
            cachedDragonHead = null;
            for (int i = 0; i < cachedDragonSegs.Length; i++) cachedDragonSegs[i] = null;
            if (!dragonRoot) return;

            foreach (var tr in dragonRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == "dragon_head")
                    cachedDragonHead = tr;
                else if (tr.name.StartsWith("segment_"))
                {
                    if (int.TryParse(tr.name.Substring(8), out int idx) && idx >= 1 && idx <= 52)
                        cachedDragonSegs[idx - 1] = tr;
                }
            }
        }

        void BuildDrop(Act a)
        {
            a.boxScale=host.rig.localScale;
            var dragon=a.Add(Prop(a.root,gifts[7].model,1));
            CacheDragonSegments(dragon);
            a.strings=new LineRenderer[10];
            for(int i=0;i<10;i++)
            {
                var c=i%3==0?new Color(.72f,.97f,1,.84f):new Color(.12f,.76f,.97f,.52f);
                var line=a.strings[i]=LakeEffects.Ribbon("龙吸水",a.root,lineMaterial,c,.07f,54);
                line.numCornerVertices=0; line.numCapVertices=0;
            }
            a.fish=new Transform[20];
            for(int i=0;i<a.fish.Length;i++)
                a.fish[i]=CreatureProp(a.root,i%3==0?"Puffer":i%3==1?"Goldfish":"CrownKoi",1);
            for(int i=0;i<3;i++)a.Add(Loop(a.root,1,Ice,.036f).transform);
        }

        Vector3 DragonPath(float x,float s)
        {
            float bend=x*PI*2.18f;
            return main.ViewportToWorldPoint(V(.56f+.344f*Sin(bend)+.035f*Sin(s*2+x*10),
                .68f+.115f*Sin(bend*.93f)+.034f*Sin(s*2.8f-x*13)+.28f*(1-Blend(0,1.55f,s)*Blend(12,10.58f,s)),
                8.6f+4.3f*x+1.65f*Sin(x*PI)));
        }

        Vector3 Whirlpool(Vector3 pool,Vector3 mouth,float v,float angle,float r)
        {
            float radius=r*(.14f+.86f*Pow(1-v,2.2f));
            return Vector3.Lerp(pool,mouth,v)+radius*(Across*Cos(angle)+Away*Sin(angle))
                +Across*(Sin(PI*v)*.26f*Sin(t*4+v*5));
        }

        void Drop(Act a,float u,float fade)
        {
            float s=u*12;
            var up=Vector3.up;
            float draw=Blend(1,2.4f,s)*Blend(7.48f,6.28f,s);
            float level=1.08f*Blend(1.68f,5.92f,s)*Blend(11.77f,9.54f,s);
            Shader.SetGlobalFloat("_QLShowNight",fade*.49f);
            Shader.SetGlobalFloat("_QLDrain",level);
            boatDrop=level;
            for(int i=1;i<seats.Length;i++)if(seats[i])seats[i].transform.position-=up*level;
            var pool=ShowWater()+Away*1.75f-up*level;
            var head=DragonPath(0,s);
            float scale=1.33f*fade;
            var dir=(-Across*.58f-Away*.73f-up*(.52f+.18f*Sin(6*s))).normalized;
            if(cachedDragonHead){
                cachedDragonHead.position=head;
                cachedDragonHead.rotation=Quaternion.LookRotation(dir)*Quaternion.Euler(0,-90,0);
                cachedDragonHead.localScale=Vector3.one*scale;
            }
            for(int i=0;i<52;i++){
                var seg=cachedDragonSegs[i];if(!seg)continue;
                float x=(i+1)/52f;
                var b=DragonPath(x,s);
                seg.position=b;
                seg.rotation=Quaternion.LookRotation(DragonPath(x-.01f,s)-b)*Quaternion.Euler(0,-90,0);
                seg.localScale=Vector3.one*scale*Lerp(1.05f,.28f,x*x);
            }
            var mouth=head+dir*(.67f*scale)-up*.13f;
            for(int i=0;i<a.strings.Length;i++){
                var line=a.strings[i];line.enabled=draw>.01f;if(!line.enabled)continue;
                line.startWidth=draw*(i%3==0?.058f:.27f);line.endWidth=draw*.048f;
                for(int j=0;j<54;j++){
                    float v=j/53f;
                    line.SetPosition(j,Whirlpool(pool,mouth,v,v*11.2f-s*6+i*2.4f,(1.28f+.42f*Sin(i*11+s))*draw));
                }
            }
            for(int i=0;i<3;i++){
                var ring=a.parts[i+1];ring.position=pool+up*.035f;
                ring.rotation=Quaternion.Euler(90,0,0);
                ring.localScale=Vector3.one*draw*(.3f+2.1f*Repeat(.33f*i-s*.69f,1));
            }
            if(draw>.1f&&t>a.beat){
                a.beat=t+.115f;fx.Splash(pool+Across*Sin(s*11),Color.white,17);
            }
            for(int i=0;i<a.fish.Length;i++){
                float v=InverseLerp(1.5f+i*.182f,3.2f+i*.182f,s);
                var fish=a.fish[i];
                float q=i*4.18f+v*7.4f;
                fish.position=Whirlpool(pool,mouth,v,q,2.4f);
                fish.rotation=Quaternion.LookRotation(Away)*Quaternion.Euler(20*Sin(q),42*Cos(q),70+Sin(q)*55+360*v);
                fish.localScale=Vector3.one*(1.24f+.32f*Cos(i)) * Blend(0,.14f,v)*Blend(1,.85f,v);
            }
            float lift=Blend(3.38f,6.22f,s),spit=Blend(8.78f,10.47f,s);
            float shake=Blend(6.4f,6.84f,s)*Blend(8.85f,8.5f,s);
            var rig=host.rig;
            var home=rig.position;
            float gulp=Blend(7.58f,8.32f,s)*Blend(9.25f,8.78f,s);
            var hanging=mouth-up*(1.93f+.12f*Sin(s*12))*(1-gulp)-Away*.24f;
            rig.localScale=a.boxScale*(1-.995f*gulp);
            if(gulp>.98f)MaskActor();else RevealHost();
            var at=Vector3.Lerp(home,hanging,lift)+Sin(PI*lift)*(Across*(1.34f+Cos(s*6)) + Away*(1.13f+Sin(s*6)));
            at=Vector3.Lerp(at,home,spit)+Sin(PI*spit)*(up*1.12f+Across*.88f-Away*.25f);
            float tumble=lift*(1-spit);
            rig.rotation=Quaternion.AngleAxis(lift*360+spit*360+shake*18*Sin(s*17),Away)*
                Quaternion.Slerp(rig.rotation,Quaternion.LookRotation(Away),tumble);
            // Rotate around the torso instead of swinging the whole body around the feet.
            var pivot=up*(.95f*(1-gulp));
            rig.position=at+pivot-Quaternion.AngleAxis(lift*360+spit*360+shake*18*Sin(s*17),Away)*pivot;
            if(!a.fired&&s>=3.45f){a.fired=true;PlaySfx(SfxKind.StrikeHook);KickCamera(.43f);}
            if(s>=8.78f&&a.variant==0){a.variant=1;PlaySfx(SfxKind.DizzyDuck);fx.Splash(mouth,Color.white,32);}
            if(!a.landed&&s>=10.46f){a.landed=true;fx.Splash(home,Color.white,52);PlaySfx(SfxKind.WaterHeavy);KickCamera(.7f);}
        }

        // Only suspend rendering. Boat simulation and viewer progress keep running.
        readonly System.Collections.Generic.List<Renderer> airborneHidden = new System.Collections.Generic.List<Renderer>();
        bool fleetHidden;
        void SetFleetHidden(bool hide)
        {
            if(fleetHidden==hide)return;
            fleetHidden=hide;
            if(!hide){
                foreach(var r in airborneHidden)if(r)r.forceRenderingOff=false;
                airborneHidden.Clear();
                return;
            }
            for(int i=1;i<seats.Length;i++){
                if(!seats[i])continue;
                foreach(var r in seats[i].GetComponentsInChildren<Renderer>(true)){
                    if(r.forceRenderingOff)continue;
                    airborneHidden.Add(r);
                    r.forceRenderingOff=true;
                }
            }
        }

        void BuildRocket(Act a) { fx.PlayRocketLaunch(host.transform.position,a.level); }

        void Rocket(Act a,float u,float fade)
        {
            orbit=Blend(0,.27f,u)*Blend(1,.70f,u);
            skyLift=58*Blend(.09f,.46f,orbit);
            SetFleetHidden(orbit>.145f);
            Shader.SetGlobalFloat("_QLSpace",orbit);
            var rig=host.rig;
            rig.position+=Vector3.up*skyLift;
            var center=main.ViewportToWorldPoint(V(.49f+.083f*Sin(5*u),.302f+.033f*Sin(8*u),6.5f));
            center.y+=skyLift-(main.transform.position.y-(Vertical && portrait ? portrait.position.y : home.y));
            rig.position=Vector3.Lerp(rig.position,center,orbit);
            rig.rotation=Quaternion.Slerp(rig.rotation,Quaternion.LookRotation(Away)*Quaternion.Euler(17*Sin(9*u),15+39*Sin(8*u),24*Cos(8*u)),orbit);
            float roll=360*Blend(.23f,.68f,u);
            var pivot=rig.position+Vector3.up*.94f;
            rig.RotateAround(pivot,main.transform.forward,roll);
            if(!a.landed&&u>=1){
                a.landed=true;
                PlaySfx(SfxKind.SpaceReturnLand);KickCamera(.87f);
                fx.SpawnLandingBurst(host.transform.position);
            }
        }
    }
}
