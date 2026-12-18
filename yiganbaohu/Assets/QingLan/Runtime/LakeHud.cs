using UnityEngine;
using static UnityEngine.Mathf;
namespace QingLan {
 public class LakeHud {
    readonly LakeDirector lake;
    readonly Color navy=new Color(.02f,.061f,.117f,.88f),ivory=new Color(1,.96f,.85f),gold=new Color(1,.806f,.465f);
    readonly Color mint=new Color(.42f,1,.86f),coral=new Color(1,.535f,.57f),blue=new Color(.57f,.8f,.96f);
    readonly GUIStyle label,field;
    readonly Rect[] tags;
    readonly int[] quantities={1,5,10};
    readonly Texture2D panel;
    float w,h,scale;
    bool narrow,foldMenu;
    Rect menu,crew;
    public LakeHud(LakeDirector l){
        lake=l;tags=new Rect[l.seats.Length];
        label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=l.font,richText=false,
            padding=new RectOffset(),clipping=TextClipping.Clip,wordWrap=false};
        field=new GUIStyle(GUI.skin.textField){font=l.font,alignment=TextAnchor.MiddleLeft,fontSize=16,padding=new RectOffset(7,7,2,2)};
        panel=new Texture2D(1,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        for(int i=0;i<64;i++)panel.SetPixel(0,i,Color.Lerp(new Color(.035f,.06f,.135f,.93f),new Color(.048f,.19f,.26f,.91f),Pow(i/63f,4)));
        panel.Apply(false,true);
    }
    public void Dispose(){if(panel)Object.Destroy(panel);}
    static void Fill(Rect r,Color c){
        var prev=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prev;
    }
    void Box(Rect r){
        Fill(r,navy);
        Fill(new Rect(r.x,r.y,r.width,1),new Color(.98f,.8f,.48f,.7f));
        Fill(new Rect(r.x,r.yMax-1,r.width,1),new Color(.98f,.8f,.48f,.4f));
    }
    void Text(Rect r,string txt,int sz,Color c,Font face=null,TextAnchor align=TextAnchor.MiddleCenter,bool bold=false){
        label.font=face?face:lake.font;label.fontSize=sz;label.normal.textColor=c;label.alignment=align;
        label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        GUI.Label(r,txt,label);
    }
    void Fit(Rect r,string txt,int sz,Color c,TextAnchor align=TextAnchor.MiddleCenter){
        label.font=lake.font;label.fontSize=sz;label.fontStyle=FontStyle.Normal;
        float width=label.CalcSize(new GUIContent(txt)).x;
        if(width>r.width)sz=Max(10,FloorToInt(sz*r.width/width));
        Text(r,txt,sz,c,null,align);
    }
    bool Click(Rect r,string txt,int sz=15,bool solid=false){
        Box(r);bool hot=r.Contains(Event.current.mousePosition);
        if(solid||hot)Fill(r,solid?gold:new Color(.2f,.55f,.75f,.3f));
        Text(r,txt,sz,solid?navy:ivory,null,TextAnchor.MiddleCenter,solid);
        if(!GUI.Button(r,GUIContent.none,GUIStyle.none))return false;
        GUI.FocusControl(null);return true;
    }
    void Inputs(ref string who,ref string cmd,bool end){
        var e=Event.current;
        if(e.type!=EventType.KeyDown)return;
        bool typing=GUI.GetNameOfFocusedControl()=="nickname"||GUI.GetNameOfFocusedControl()=="chat";
        if(typing){
            if(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter){
                lake.Submit(who,cmd);GUI.FocusControl(null);e.Use();
            }else if(e.keyCode==KeyCode.Escape){GUI.FocusControl(null);e.Use();}
            return;
        }
        if(e.keyCode==KeyCode.H){lake.hidePanel=!lake.hidePanel;e.Use();return;}
        if(end)return;
        if(e.keyCode==KeyCode.Space){lake.Steady();e.Use();return;}
        int i=(int)e.keyCode-(int)KeyCode.Alpha0;
        if(i<0||i>8)i=(int)e.keyCode-(int)KeyCode.Keypad0;
        if(i==0)lake.Tour();
        else if(i>=1&&i<=8)lake.PlayGift(LakeDirector.GiftAt(i-1),who,lake.GroupSize);
        else if(e.keyCode==KeyCode.L)lake.PlayGift(0,who,1);
        else return;
        e.Use();
    }
    void Icon(Rect r,int cell,float pulse){
        // Only transform the icon. Keep the entire row clickable and the copy still.
        var saved=GUI.matrix;
        float phase=lake.Clock*2.6f+cell*.88f;
        float angle=cell<0?0:Sin(phase)*6f+360f*SmoothStep(0,1,pulse);
        float size=1+.035f*Sin(phase)+.16f*Sin(PI*pulse);
        var p=r.center;
        GUI.matrix=saved*Matrix4x4.TRS(new Vector3(p.x,p.y,0),Quaternion.Euler(0,0,angle),new Vector3(size,size,1))*
            Matrix4x4.Translate(new Vector3(-p.x,-p.y,0));
        if(cell<0){
            if(lake.likeIcon)GUI.DrawTexture(r,lake.likeIcon,ScaleMode.ScaleToFit,true);
        }else{
            float u=(cell%4)*.25f,v=(1-cell/4)*.5f;
            GUI.DrawTextureWithTexCoords(r,lake.icons,new Rect(u+.002f,v+.004f,.246f,.492f),true);
        }
        GUI.matrix=saved;
    }
    void Frame(Rect r){
        Fill(new Rect(r.x+2,r.y+3,r.width,r.height),new Color(.005f,.02f,.047f,.53f));
        GUI.DrawTexture(r,panel);
        var brass=new Color(.94f,.75f,.46f,.68f);
        for(int i=0;i<2;i++){
            float x=i==0?r.x:r.xMax-1,y=i==0?r.y:r.yMax-1;
            Fill(new Rect(x,r.y,1,r.height),brass);
            Fill(new Rect(r.x,y,r.width,1),brass);
            for(int j=0;j<2;j++){
                float edge=j==0?r.y+3:r.yMax-5;
                Fill(new Rect(i==0?x+3:x-19,edge,17,2),gold);
                Fill(new Rect(i==0?x+3:x-4,j==0?edge:edge-12,2,14),gold);
            }
        }
    }
    void Gifts(string who){
        Frame(menu);
        float x=menu.x+7,y=menu.y+5,b=menu.width-14;
        if(foldMenu){
            Text(new Rect(x+6,menu.y+6,b-58,28),"发「加入」上船",16,ivory,null,TextAnchor.MiddleCenter,true);
            if(Click(new Rect(x+b-49,menu.y+8,46,24),"展开",13)||GUI.Button(menu,GUIContent.none,GUIStyle.none)){
                GUI.FocusControl(null);foldMenu=false;
            }
            return;
        }
        Text(new Rect(x+6,y,b-58,27),"发「加入」上船",16,ivory,null,TextAnchor.MiddleCenter,true);
        if(Click(new Rect(x+b-49,y+2,46,24),"收起",13))foldMenu=true;
        y+=30;
        Text(new Rect(x,y,45,26),"组刷",14,gold);
        float step=(b-48)/3;
        for(int j=0;j<3;j++){
            int n=quantities[j];
            if(Click(new Rect(x+48+step*j,y,step-3,26),"×"+n,15,lake.GroupSize==n))lake.SelectGroup(n);
        }
        y+=31;
        float row=(menu.yMax-y-7)/8,icon=Min(39,row-3);
        float age=lake.Clock-lake.GiftTime;
        for(int i=0;i<8;i++){
            int id=LakeDirector.GiftAt(i);
            var r=new Rect(x,y+i*row,b,row);
            bool active=lake.LastGift==id&&age<LakeDirector.Window;
            bool aid=id==2||id==4||id==6||id==LakeDirector.Mirror;
            var tint=aid?mint:coral;
            if(active||r.Contains(Event.current.mousePosition))
                Fill(r,new Color(tint.r,tint.g,tint.b,active?.18f:.09f));
            Fill(new Rect(x+3,r.y,b-6,1),new Color(.68f,.85f,1,.15f));
            Text(new Rect(x,r.y,15,row),(i+1).ToString(),11,gold);
            Icon(new Rect(x+15,r.center.y-icon*.5f,icon,icon),i,active?Clamp01(age/.56f):0);
            float tx=x+icon+18;
            Fit(new Rect(tx,r.y,65,row),lake.Gift(id).title,15,ivory,TextAnchor.MiddleLeft);
            Fit(new Rect(tx+64,r.y,r.xMax-tx-68,row),lake.Effect(id,lake.GroupSize),15,tint,TextAnchor.MiddleRight);
            if(active)Fill(new Rect(x,r.yMax-2,b*(1-age/LakeDirector.Window),2),gold);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
                GUI.FocusControl(null);lake.PlayGift(id,who,lake.GroupSize);
            }
        }
    }
    void Names(bool controls){
        int n=0;
        for(int i=0;i<lake.seats.Length;i++){
            var a=lake.seats[i];
            if(!a.gameObject.activeSelf||(i>0&&lake.InFlight))continue;
            var p=lake.main.WorldToScreenPoint(a.LabelPosition);
            if(p.z<=0)continue;
            bool host=i==0,focus=!host&&a.nickname==lake.Fleet.FocusId&&lake.Clock<lake.Fleet.FocusUntil;
            var c=host?gold:focus?mint:Color.white;
            string name=(host?"主播  ":"")+a.nickname+"  "+a.caught;
            label.font=lake.font;label.fontSize=14;label.fontStyle=FontStyle.Normal;
            float full=label.CalcSize(new GUIContent(name)).x;
            float width=Clamp(full+18,64,narrow?151:208);
            bool compact=!host&&!focus&&lake.Fleet.Count>7;
            if(compact)width=Clamp(full*.8f+10,46,94);
            bool twoLines=!compact&&full>(width-6)*1.36f;
            float height=compact?18:twoLines?37:24;
            float x=p.x/scale,y=h-p.y/scale;
            float minY=narrow?164:119;
            Rect tag=new Rect(Clamp(x-width/2,3,w-width-3),Clamp(y-height-5,minY,h-height-9),width,height);
            // Stack close labels upwards, keeping them out of the gift board and fleet controls.
            for(int pass=0;pass<=n+2;pass++){
                float prior=tag.y;
                if(controls&&tag.Overlaps(menu))tag.y=menu.y-height-4;
                if(controls&&tag.Overlaps(crew))tag.y=crew.y-height-4;
                for(int j=0;j<n;j++)if(tag.Overlaps(tags[j]))tag.y=tags[j].y-height-3;
                if(tag.y==prior)break;
            }
            if(tag.y<minY)tag.y=minY;
            tags[n++]=tag;
            if(y-tag.yMax>12)Fill(new Rect(Clamp(x,tag.x+4,tag.xMax-4),tag.yMax,1,y-tag.yMax-2),new Color(c.r,c.g,c.b,.5f));
            Fill(tag,focus?new Color(.03f,.27f,.28f,.96f):navy);
            if(twoLines){
                int split=name.Length/2;
                if(char.IsLowSurrogate(name[split]))split++;
                Fit(new Rect(tag.x+2,tag.y,tag.width-4,17),name.Substring(0,split),13,c);
                Fit(new Rect(tag.x+2,tag.y+17,tag.width-4,17),name.Substring(split),13,c);
            }else Fit(new Rect(tag.x+3,tag.y,tag.width-6,height-2),name,compact?11:14,c);
            Fill(new Rect(tag.x,tag.yMax-2,tag.width*a.progress,2),host||a.progress>=.7f?gold:mint);
        }
    }
    void Standings(Rect r){
        for(int j=0;j<3;j++){
            var v=lake.Fleet.Leader(j);
            if(v==null)break;
            float y=r.y+j*r.height/3;
            Text(new Rect(r.x,y,24,r.height/3),(j+1).ToString(),14,j==0?gold:blue);
            Fit(new Rect(r.x+30,y,r.width-95,r.height/3),v.id,15,ivory,TextAnchor.MiddleLeft);
            Text(new Rect(r.xMax-64,y,58,r.height/3),v.caught+" 条",14,mint,null,TextAnchor.MiddleRight);
        }
    }
    void Crew(string who){
        var fleet=lake.Fleet;
        float x=crew.x+7,y=crew.y+5,b=crew.width-14;
        Frame(crew);
        Text(new Rect(x,y,b,24),"渔获榜   /   "+fleet.Count+" 位钓友",15,gold,null,TextAnchor.MiddleCenter,true);
        Standings(new Rect(x,y+25,b,68));
        y+=98;
        if(Click(new Rect(x,y,27,29),"<"))fleet.Show(fleet.Page-1,lake.Clock);
        Fit(new Rect(x+28,y,b-122,29),"同屏 "+Mathf.Min(fleet.Count,lake.seats.Length-1)+"/"+fleet.Count,14,ivory);
        if(Click(new Rect(x+b-92,y,27,29),">"))fleet.Show(fleet.Page+1,lake.Clock);
        if(Click(new Rect(x+b-60,y,60,29),fleet.Auto?"轮播中":"轮播关",13,fleet.Auto))fleet.Toggle(lake.Clock);
        y+=34;
        if(Click(new Rect(x,y,b*.5f-2,31),"模拟 +50",14)){
            fleet.Populate(lake.Clock);lake.Hint("已加入 50 位钓友，共 "+fleet.Pages+" 支船队");
        }
        var viewer=fleet.Find(who.Trim());
        var reel=new Rect(x+b*.5f+2,y,b*.5f-2,31);
        bool ready=viewer!=null&&viewer.progress>=.7f;
        string action=viewer==null?"提竿 +2":ready?"提竿 +2":"提竿 "+FloorToInt(100*viewer.progress)+"%";
        if(Click(reel,action,14,ready))lake.Submit(who,"提竿");
        if(viewer!=null)Fill(new Rect(reel.x,reel.yMax-3,reel.width*viewer.progress,3),ready?gold:mint);
        y+=36;
        var like=new Rect(x,y,b,34);
        if(Click(like,""))lake.PlayGift(0,who,1);
        Icon(new Rect(x+8,y+1,32,32),-1,lake.LastGift==0?Clamp01((lake.Clock-lake.GiftTime)/.38f):0);
        Text(new Rect(x+42,y,b-45,34),"点赞  "+lake.Effect(0,1)+"   L",14,ivory);
    }
    void Chat(ref string who,ref string cmd){
        float width=Min(w-20,620),x=(w-width)*.5f,y=h-52;
        float idWidth=width*.30f;
        Box(new Rect(x,y,width,45));
        Text(new Rect(x+3,y,36,45),"ID",16,gold);
        GUI.SetNextControlName("nickname");who=GUI.TextField(new Rect(x+38,y+5,idWidth,34),who,32,field);
        GUI.SetNextControlName("chat");cmd=GUI.TextField(new Rect(x+45+idWidth,y+5,width-idWidth-194,34),cmd,36,field);
        if(Click(new Rect(x+width-142,y+5,60,34),"发送",15,true))lake.Submit(who,cmd);
        if(Click(new Rect(x+width-77,y+5,71,34),"加入/找我",13))lake.JoinViewer(who);
    }
    public void Draw(ref string who,ref string cmd,bool end){
        narrow=Screen.width<Screen.height;
        scale=Max(.1f,narrow?Min(Screen.width/488f,Screen.height/800f):Min(Screen.width/1260f,Screen.height/698f));
        w=Screen.width/scale;h=Screen.height/scale;
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        try{
            if(!lake.Closing||end)Inputs(ref who,ref cmd,end);
            bool controls=!lake.hidePanel&&!lake.Closing;
            float cx=w*.5f,menuWidth=narrow?224:258;
            float boardHeight=narrow?364:462;
            menu=foldMenu
                ?new Rect(w-menuWidth-10,(narrow?h-60:h-77)-40,menuWidth,40)
                :new Rect(w-menuWidth-10,narrow?h-60-boardHeight:(h-boardHeight)/2,menuWidth,boardHeight);
            crew=new Rect(10,narrow?h-270:h-287,narrow?Min(244,w-menuWidth-28):249,210);
            if(controls){
                const string gameTitle="一竿爆护";
                Text(new Rect(10,6,narrow?189:270,48),gameTitle,narrow?31:42,new Color(.02f,.12f,.22f,.85f),lake.brush);
                Text(new Rect(9,4,narrow?189:270,48),gameTitle,narrow?31:42,ivory,lake.brush);
                if(Click(new Rect(w-222,12,124,34),lake.Touring?"停止连播":"礼物连播  0"))lake.Tour();
            }
            if(!end&&Click(new Rect(w-91,12,81,34),lake.hidePanel?"显示 H":"隐藏 H"))lake.hidePanel=!lake.hidePanel;
            float top=narrow&&!end?56:10;
            int left=CeilToInt(Max(0,lake.duration-lake.Clock));
            Rect score=new Rect(cx-165,top,330,48);Box(score);
            Text(score,"主播渔获  "+lake.seats[0].caught+" / "+lake.goal+"     "+(left/60).ToString("00")+" : "+(left%60).ToString("00"),20,ivory);
            Fill(new Rect(score.x,score.yMax-4,score.width*Clamp01(lake.seats[0].progress),3),gold);
            if(!end){
                Names(controls);
                var tide=new Rect(cx-165,top+49,330,25);
                Box(tide);Fit(tide,lake.Tide,14,mint);
            }
            if(controls){
                Gifts(who);Crew(who);Chat(ref who,ref cmd);
                if(lake.Shields>0){
                    var shield=new Rect(menu.xMax-122,menu.y-30,122,26);
                    Box(shield);Text(shield,"魔法镜  ×"+lake.Shields,14,mint);
                }
            }
            if(!end&&lake.Status!=""){
                Rect toast=new Rect(cx-183,top+76,366,29);Box(toast);Fit(toast,lake.Status,16,ivory);
            }
            if(end){
                var panelRect=new Rect(cx-173,h*.5f-138,346,276);Frame(panelRect);
                Text(new Rect(panelRect.x,panelRect.y+13,346,50),lake.Status,28,ivory);
                Text(new Rect(panelRect.x,panelRect.y+64,346,28),"钓友渔获榜   /   "+lake.Fleet.Count+" 人",16,gold);
                Standings(new Rect(panelRect.x+36,panelRect.y+97,274,100));
                if(Click(new Rect(cx-81,panelRect.y+214,162,43),"再来一局",18,true))lake.RestartRound();
            }
        } finally { GUI.matrix=old; }
    }
 }
}
