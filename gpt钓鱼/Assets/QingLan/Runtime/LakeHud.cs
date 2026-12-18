using UnityEngine;
using static UnityEngine.Mathf;
namespace QingLan {
 public class LakeHud {
    readonly LakeDirector lake;
    readonly Color navy=new Color(.014f,.05f,.11f,.89f),ivory=new Color(1,.945f,.805f),gold=new Color(1,.804f,.45f);
    GUIStyle label,field;
    public LakeHud(LakeDirector l){
        lake=l;label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=l.font,richText=false,padding=new RectOffset()};
        field=new GUIStyle(GUI.skin.textField){font=l.font,alignment=TextAnchor.MiddleLeft,fontSize=16,padding=new RectOffset(9,7,2,2)};
    }
    void Fill(Rect r,Color c){var prev=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prev;}
    void Box(Rect r){
        Fill(r,navy);Fill(new Rect(r.x,r.y,r.width,1),new Color(.98f,.8f,.48f,.68f));
        Fill(new Rect(r.x,r.yMax-1,r.width,1),new Color(.98f,.8f,.48f,.39f));
    }
    void Text(Rect r,string txt,int sz,Color c,Font face=null){
        label.font=face?face:lake.font;label.fontSize=sz;label.normal.textColor=c;GUI.Label(r,txt,label);
    }
    bool Click(Rect r,string txt,int sz=16,bool solid=false){
        Box(r);bool hot=r.Contains(Event.current.mousePosition);
        if(solid||hot)Fill(r,solid?gold:new Color(.2f,.55f,.75f,.3f));
        Text(r,txt,sz,solid?navy:ivory);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    public void Draw(ref string who,ref string cmd,bool end){
        bool narrow=lake.main.aspect<1;
        float scale=narrow?Screen.width/488f:Min(Screen.width/1260f,Screen.height/698f);
        scale=Max(.15f,scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        var e=Event.current;
        if(e.type==EventType.KeyDown){
            bool typing=GUI.GetNameOfFocusedControl()=="nickname"||GUI.GetNameOfFocusedControl()=="chat";
            if(typing&&(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter)){
                lake.Submit(who,cmd);GUI.FocusControl(null);e.Use();
            }else if(!typing){
                int i=(int)e.keyCode-(int)KeyCode.Alpha0;
                if(i>=0&&i<=8){if(i==0)lake.Tour();else lake.PlayGift(i-1);e.Use();}
                else if(e.keyCode==KeyCode.H){lake.hidePanel=!lake.hidePanel;e.Use();}
            }
        }
        float cx=w*.5f;
        if(!lake.hidePanel){
            Text(new Rect(12,9,narrow?197:280,67),"钓鱼别捣蛋",narrow?34:46,ivory,lake.brush);
            Text(new Rect(22,68,narrow?175:252,25),"青岚湖  ·  月夜篇   /   "+lake.Count+" 人在钓",15,gold);
            if(Click(new Rect(w-238,22,124,38),lake.Touring?"停止连播":"礼物连播  0"))lake.Tour();
        }
        if(Click(new Rect(w-105,22,88,38),lake.hidePanel?"显示  H":"隐藏  H")){lake.hidePanel=!lake.hidePanel;GUI.FocusControl(null);}
        float top=narrow?108:22;
        int left=CeilToInt(Max(0,lake.duration-lake.Clock));
        Rect score=new Rect(cx-163,top,326,58);Box(score);
        Text(score,"主播渔获   "+lake.seats[0].caught+" / "+lake.goal+"       "+(left/60).ToString("00")+" : "+(left%60).ToString("00"),21,ivory);
        Fill(new Rect(score.x,score.yMax-4,score.width*Clamp01(lake.seats[0].progress),3),gold);
        foreach(var a in lake.seats){
            if(!a.gameObject.activeSelf)continue;
            var p=lake.main.WorldToScreenPoint(a.LabelPosition);if(p.z<=0)continue;
            bool host=a==lake.seats[0];
            string name=(host?"主播  ·  ":"")+a.nickname+"  "+a.caught;
            float width=name.Length*15+10;
            Rect tag=new Rect(Clamp(p.x/scale-width/2,2,w-width-2),Max(h-p.y/scale-37,top+71),width,28);
            Box(tag);Text(tag,name,15,host?gold:Color.white);
        }
        if(lake.Status!=""&&!end){
            Rect toast=new Rect(cx-183,narrow?top+79:h-(lake.hidePanel?82:172),366,38);Box(toast);Text(toast,lake.Status,17,ivory);
        }
        if(!lake.hidePanel&&!end){
            float x=narrow?13:cx-608,y=narrow?h-238:h-115;
            float bw=narrow?w-26:283;
            Box(new Rect(x,y,bw,narrow?55:98));
            Text(new Rect(x+6,y+5,69,38),"昵称",16,ivory);
            GUI.SetNextControlName("nickname");who=GUI.TextField(new Rect(x+68,y+8,narrow?94:203,35),who,8,field);
            GUI.SetNextControlName("chat");cmd=GUI.TextField(new Rect(x+(narrow?169:10),y+(narrow?8:53),narrow?193:177,35),cmd,18,field);
            if(Click(new Rect(x+bw-86,y+(narrow?8:53),76,35),"发送",17,true)){lake.Submit(who,cmd);GUI.FocusControl(null);}
            float startX=narrow?13:x+bw+12,startY=narrow?y+63:y;
            float dx=narrow?(w-20)/4:116;
            for(int j=0;j<8;j++){
                Rect slot=new Rect(startX+(j%(narrow?4:8))*dx,startY+(narrow?j/4*83:0),dx-6,narrow?77:98);
                if(Click(slot,"")){lake.PlayGift(j);GUI.FocusControl(null);}
                float side=narrow?46:62;
                GUI.DrawTextureWithTexCoords(new Rect(slot.center.x-side*.5f,slot.y+2,side,side),
                    lake.icons,new Rect(.25f*(j%4),.5f*(1-j/4),.25f,.5f));
                Text(new Rect(slot.x+4,slot.y+4,18,20),(j+1).ToString(),12,gold);
                Text(new Rect(slot.x,slot.yMax-30,slot.width,25),lake.gifts[j].title,16,ivory);
            }
        }
        if(end){
            var panel=new Rect(cx-177,h*.5f-94,354,188);Box(panel);
            Text(new Rect(panel.x,panel.y+19,354,72),lake.Status,29,gold);
            if(Click(new Rect(cx-81,panel.y+111,162,49),"再来一局",18,true))lake.RestartRound();
        }
        GUI.matrix=old;
    }
 }
}
