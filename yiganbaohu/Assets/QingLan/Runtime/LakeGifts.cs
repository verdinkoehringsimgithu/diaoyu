using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan
{
    public partial class LakeDirector
    {
        // Keep the original scene's model and sound indices. Mirror uses a ring of light.
        public const int Mirror = 8;
        public LakeGift mirror = new LakeGift {
            title="魔法镜",caption="镜湖护盾",seconds=2.6f,color=new Color(.68f,.76f,1f)
        };
        public LakeGift Gift(int id) => id == Mirror ? mirror : gifts[id];
        // Atlas cell and number key share this order. The like action is independent.
        public static int GiftAt(int cell) => cell==2?Mirror:cell<2?cell+1:cell;
        public int GroupSize {get; private set;} = 1;
        public int Shields => guard;
        public int LastGift {get; private set;}
        public int Combo {get; private set;}
        public float GiftTime {get; private set;}
        public string Sender {get; private set;}
        public const float Window = 3;
        float drain;
        int reflect;
        struct Control {public int id,tier; public float seconds;}
        readonly Queue<Control> controls=new Queue<Control>();
        struct Chain { public int count; public float end; }
        struct Hit { public int amount; public float at; }
        readonly Dictionary<(string,int),Chain> chains = new Dictionary<(string,int),Chain>();
        readonly Queue<Hit> hits = new Queue<Hit>();
        public void SelectGroup(int n) { if(n==1 || n==5 || n==10) GroupSize=n; }

        void ResetGifts(){
            chains.Clear(); hits.Clear(); LastGift=-1; GiftTime=-10; Combo=0;
            drain=reflect=0;controls.Clear();ClearShows();Sender="";
        }
        static int Tier(int n) => n>=10 ? 3 : n>=5 ? 2 : n>0 ? 1 : 0;
        static int Units(int count)=>count+(count>=10?3:count>=5?1:0);
        static int Drop(int count)=>count>=10?5:count>=5?2:0;
        float Seconds(int id,int n)=>Mathf.Max(.1f,gifts[id].seconds)*Units(n);
        float DonutTime(int n)=>Seconds(3,n);
        public string Effect(int id,int quantity){
            int n=Units(quantity);
            string time=(id==3||id==4||id==6||id==7)?Seconds(id,quantity).ToString("0.#")+"秒":"";
            switch(id){
                case 0:return "收线 +"+Mathf.RoundToInt(likeBoost*100)+"%";
                case 1:return "空收 "+n+"竿";
                case 2:return n+"竿×"+bigFish+(quantity==10?" +50":"");
                case 3:return "眩晕 "+time;
                case 4:return "加速"+time+(quantity==10?" +40":"");
                case 5:return "炸鱼 -"+lostFish*n;
                case 6:return "抽水"+time+(quantity>=5?" +"+Drop(quantity)*bonus:"");
                case 7:return "腾空"+time+(quantity==10?" 清零":"");
                default:return "护盾 "+n+(quantity==10?" 反弹":" 层");
            }
        }
        bool TryGift(string who,string s){
            int n=1;
            int split=s.LastIndexOfAny(new[]{'x','X','×','*',' '});
            if(split>0 && int.TryParse(s.Substring(split+1),out int count)){
                n=count;s=s.Substring(0,split).TrimEnd();
            }
            if(s=="红仙女棒")s=gifts[1].title;
            for(int i=0;i<=Mirror;i++){
                if(s!=Gift(i).title)continue;
                PlayGift(i,who,n);return true;
            }
            return false;
        }
        public void PlayGift(int id) => PlayGift(id,nickname,GroupSize);
        public void PlayGift(int id,string who,int quantity){
            playingTour=false;
            SendGift(who,id,id==0?1:quantity);
        }
        // Counts are deltas. A quick series and a batch cross the same thresholds.
        void SendGift(string who,int id,int quantity){
            if(Closing||!fx||id<0||id>Mirror)return;
            if(quantity<1||quantity>10){Hint("每次模拟可送 1 到 10 件");return;}
            who=string.IsNullOrWhiteSpace(who)?"访客":who.Trim();
            var key=(who,id);
            chains.TryGetValue(key,out var chain);
            int previous=id==0 || chain.end<=t ? 0 : chain.count;
            while(quantity>0){
                int take=Math.Min(quantity,10-previous);
                int total=previous+take;
                if(id!=0)chains[key]=new Chain{count=total%10,end=t+Window};
                LastGift=id;Sender=who;Combo=total;GiftTime=t;
                Activate(id,previous,total);
                quantity-=take;previous=0;
            }
        }
        void StartControl(Control c){
            if(c.id==3){
                spin=Mathf.Max(t,spin)+c.seconds;BeginDonut(c.tier);
            }else{
                if(c.id==6)drain=Mathf.Max(t,drain)+c.seconds;
                else jet=Mathf.Max(t,jet)+c.seconds;
                StartShow(c.id,c.tier,c.id==6?drain-t:jet-t);
            }
        }
        bool Busy(int id)=>(id!=3&&spin>t)||(id!=6&&drain>t)||(id!=7&&jet>t);
        void Activate(int id,int previous,int total){
            var g=Gift(id);
            int tier=Tier(total),gain=Units(total)-Units(previous);
            bool final=total==10;
            Hint(Sender+"  "+g.title+(id==0?"":" ×"+total)+"  "+Effect(id,total));
            if(guard>0 && (id==1||id==3||id==5||id==6||id==7)){
                int blocked=Math.Min(guard,gain);
                guard-=blocked;gain-=blocked;
                bool bounce=reflect>0;
                reflect=Math.Min(guard,Math.Max(0,reflect-blocked));
                Hint("魔法镜抵消 "+blocked+" 层 · 剩 "+guard+" 层");
                fx.Cast(Mirror,mirror,bounce?3:1);
                StartShow(Mirror,bounce?3:1,2.4f,bounce?Sender:null);
                if(bounce&&id==7){
                    var a=shows[Mirror];a.rocket=true;
                    var r=a.Add(Node(a.root,"反射火箭"));
                    Tube(r,Vector3.zero,.54f,1.33f,White);
                    Shape(r,V(0,.69f,0),V(.56f,.62f,.56f),Red);
                    Shape(r,V(0,-1,0),V(.4f,1.14f,.4f),Gold);
                }
                if(gain==0)return;
            }
            var sound=id==Mirror&&!g.sound?gifts[0].sound:g.sound;
            if(sound&&volume>0)audioOut.PlayOneShot(sound,volume);
            if(id==3||id==6||id==7){
                if(id==6)Fleet.Award(bonus*(Drop(total)-Drop(previous)));
                if(id==7&&final)host.progress=0;
                var c=new Control{id=id,tier=tier,seconds=Mathf.Max(.1f,g.seconds)*gain};
                if((id==7&&spin>t)||(id==3&&jet>t))donutFlight=true;
                if(Busy(id))controls.Enqueue(c);else StartControl(c);
                if(id==7&&shows[7]!=null&&strong>0)shows[7].meteor=true;
                return;
            }
            fx.Cast(id,g,tier);
            if(id!=0)StartShow(id,tier,Length(id,tier));
            switch(id){
                case 0:host.progress=Mathf.Clamp01(host.progress+likeBoost);break;
                case 1:shoe+=gain;break;
                case 2:if(shows[7]!=null)shows[7].meteor=true;strong+=gain;if(final)host.caught+=50;break;
                case 4:fast=Mathf.Max(fast,t)+g.seconds*gain;if(final)host.caught+=40;break;
                case 5:hits.Enqueue(new Hit{amount=gain,at=t+g.seconds*.263f});break;
                case Mirror:guard+=gain;if(final)reflect+=gain;break;
            }
        }
        void ResolveGifts(){
            if(controls.Count>0&&t>=jet&&t>=spin&&t>=drain)StartControl(controls.Dequeue());
            int n=hits.Count;
            while(n-->0){
                var hit=hits.Dequeue();
                if(t<hit.at){hits.Enqueue(hit);continue;}
                host.caught=Mathf.Max(0,host.caught-lostFish*hit.amount);
                bang=t+1.76f;
                Hint("炸飞鱼桶  主播剩 "+host.caught+" 条");
            }
        }
        public void Impact(int id,Vector3 point,Color c,int tier){
            shock=Mathf.Max(shock,id>=5&&id<Mirror?.97f:.4f);
            fx.Splash(point,c,(id>=5?105:48)+tier*18);
        }
    }
}
