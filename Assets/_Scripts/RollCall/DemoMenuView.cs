using UnityEngine;

namespace Apeirophobia.RollCall
{
    internal sealed partial class DemoMenu
    {
        static readonly Color Ink=new Color(.014f,.025f,.033f);
        static readonly Color Ivory=new Color(1,.927f,.769f);
        static readonly Color Brass=new Color(.953f,.652f,.334f);
        static readonly Color Bone=new Color(.81f,.803f,.722f);
        static readonly string[] Keys={"W A S D","SHIFT   /   C","E","F","SPACE","Q","TAB","N   /   L","ESC"};
        static readonly string[] Actions={"Move along the room and in depth","Run  /  Crouch","Interact or descend stairs","Push, brace or answer a prompt","Climb","Look over your shoulder","Change camera or reading style","Revisit letter  /  Hold it to the light","Close document or pause"};
        GUIStyle prose;
        float Scale => Mathf.Min(Screen.height/900f,Screen.width/1200f);
        float Width => Screen.width/Scale;
        float Height => Screen.height/Scale;
        float X => Mathf.Min(164,Width*.087f);
        float Y => (Height-900)*.5f;
        Rect Row(int i)
        {
            float top=page switch {
                Page.Controls=>751, Page.Credits=>734, Page.Confirm=>487, Page.Settings=>362,
                Page.Pause=>323, Page.End=>475, _=>351 };
            float h=page==Page.Settings?85:60;
            return new Rect(X-32,Y+top+h*i,page==Page.Settings?649:430,h);
        }
        static Texture2D MakeVeil()
        {
            var t=new Texture2D(256,1,TextureFormat.RGBA32,false);
            for(int i=0;i<256;i++)
            {
                float a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.89f,i/255f));
                t.SetPixel(i,0,new Color(.006f,.018f,.026f,.9f*a));
            }
            t.wrapMode=TextureWrapMode.Clamp;
            t.Apply(false,true);
            return t;
        }
        static void Paint(Rect area,Color color,Texture2D tex=null)
        {
            GUI.color=color;
            GUI.DrawTexture(area,tex?tex:Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Type(string line,float x,float y,int size,Color ink,bool print=false,bool center=false,float width=880)
        {
            prose??=new GUIStyle();
            prose.font=print?game.schoolPrint:game.lettering;
            prose.fontSize=size;
            prose.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            Rect r=new Rect(center?x-width*.5f:x,y-size,width,size*2);
            prose.normal.textColor=new Color(0,0,0,ink.a*.84f);
            GUI.Label(r,line,prose);
            r.y-=2;
            prose.normal.textColor=ink;
            GUI.Label(r,line,prose);
        }
        static void Rule(float x,float y,float width,float angle,Color color,float weight=2f)
        {
            var before=GUI.matrix;
            GUI.matrix=before*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,angle),Vector3.one);
            Paint(new Rect(0,-weight*.5f,width,weight),color);
            GUI.matrix=before;
        }
        static void Bird(float x,float y,Color color)
        {
            Rule(x,y,31,42,color);
            Rule(x,y,26,66,color);
            Rule(x+10,y+24,14,-12,color);
            Rule(x+23,y+21,35,-39,color);
            Rule(x+23,y+21,11,13,color);
            Rule(x+34,y+23,28,-54,color);
            Rule(x+10,y+23,11,24,color);
            Rule(x+20,y+27,14,-16,color);
        }
        void Heading(string heading,string overline)
        {
            Type(overline,X,Y+131,19,Brass,true);
            Type(heading,X-5,Y+(page==Page.Title?183:203),page==Page.Title?114:86,Ivory);
            Rule(X,Y+284,115,0,Brass);
            Bird(X+128,Y+268,Ivory);
            Rule(X+194,Y+284,104,0,Brass);
        }
        void Details()
        {
            string name=saved<0?Rooms[0]:Rooms[saved];
            switch(page)
            {
                case Page.Title:Heading("Apeirophobia","R O L L   C A L L");break;
                case Page.Pause:Heading("Paused",name);break;
                case Page.Settings:Heading("Settings","S O U N D   &   V I E W");break;
                case Page.Controls:
                    Heading("Controls","K E Y B O A R D   &   M O U S E");
                    for(int i=0;i<Keys.Length;i++)
                    {
                        Type(Keys[i],X,Y+343+i*44,20,Brass,true);
                        Type(Actions[i],X+195,Y+343+i*44,31,Ivory);
                    }
                    break;
                case Page.Credits:
                    Heading("Credits","A P E I R O P H O B I A");
                    Type("ORIGINAL GRADUATION PROJECT",X,Y+342,18,Brass,true);
                    Type("Art direction",X,Y+393,28,Bone);
                    Type("Imen Ben Haj Yahia",X+256,Y+393,30,Ivory);
                    Type("Game development",X,Y+447,28,Bone);
                    Type("Mohamed Aziz Nabli",X+256,Y+447,30,Ivory);
                    Type("Haithem ElHadj",X+256,Y+487,30,Ivory);
                    Type("Supervision",X,Y+556,28,Bone);
                    Type("Dr. Asma Ben Khaled",X+256,Y+556,30,Ivory);
                    Type("Arwa Argoubi",X+256,Y+596,30,Ivory);
                    Type("ISAMM    /    Creative Digital Lab",X,Y+671,18,Brass,true);
                    break;
                case Page.Confirm:
                    Heading(pending==Choice.Quit?"Quit game?":pending==Choice.Title?"Main menu?":
                        pending==Choice.Restart?"Restart checkpoint?":"New game?","A P E I R O P H O B I A");
                    Type(pending==Choice.New?"This will replace your saved checkpoint.":
                        saved<0?"Close the game?":"Last checkpoint   /   "+name,X,Y+361,29,Ivory);
                    if(saved>=0 && pending!=Choice.New)
                        Type("Progress since that checkpoint will be lost.",X,Y+413,28,Bone);
                    break;
                case Page.End:
                    Heading("Apeirophobia","E N D   O F   D E M O");
                    Type("Thank you for playing.",X,Y+369,32,Ivory);
                    break;
            }
        }

        void Choices()
        {
            var rows=Items;
            for(int i=0;i<rows.Length;i++)
            {
                var row=Row(i);
                bool on=selected==i;
                float y=row.center.y;
                Choice item=rows[i];
                if(on)
                {
                    float x=X-28-6*(1-Mathf.Clamp01((Time.unscaledTime-lastChange)*6));
                    Rule(x,y-6,10,45,Brass,2);
                    Rule(x+7,y+1,10,135,Brass,2);
                }
                Type(Labels[(int)item],on?X+11:X,y,on?42:37,on?Ivory:Bone);
                if(item==Choice.Continue)Type(Rooms[saved],X+204,y,19,Brass,true);
                if(page==Page.Settings && item!=Choice.Back)
                {
                    float mid=row.xMax-123;
                    string value=i==0?volume+"%":i==1?sensitivity+"%":
                        Application.isEditor?"Game view":Screen.fullScreen?"Fullscreen":"Windowed";
                    if(i!=2 || !Application.isEditor)
                    {
                        Type("<",mid-104,y,25,Brass,true,true);
                        Type(">",mid+104,y,25,Brass,true,true);
                    }
                    Type(value,mid,y,19,on?Ivory:Bone,true,true);
                }
            }
            Type(page==Page.Settings?"A / D    Adjust      ESC    Back":
                page==Page.Title?"W / S    Select      ENTER    Choose":"ENTER    Choose      ESC    Back",X,Height-52,19,Bone,true);
        }

        void Ending()
        {
            float t=Age;
            float fadeOut=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9.33f,10.96f,t));
            Paint(new Rect(0,0,Width,Height),new Color(.004f,.009f,.012f,fadeOut));
            if(t<6.7f)
            {
                float a=t<2.64f?1:t<4.4f?2.64f:4.4f;
                float b=t<2.64f?2.64f:t<4.4f?4.4f:6.7f;
                float alpha=Mathf.Clamp01(Mathf.Min(t-a,b-t)*4);
                var ink=Ivory;
                ink.a=alpha;
                Type(t<2.64f?"021?":t<4.4f?"Present.":"023?",Width*.5f,Height*.903f,54,ink,false,true);
            }
            if(t>10.45f)
            {
                var ink=Ivory;
                ink.a=Mathf.Clamp01(Mathf.Min(t-10.45f,13.8f-t)*1.3f);
                Type("Apeirophobia",Width*.5f,Height*.5f,84,ink,false,true);
            }
        }

        public bool Draw()
        {
            if(page==Page.Game && fade<=0)return false;
            var matrix=GUI.matrix;
            var tint=GUI.color;
            GUI.matrix=Matrix4x4.Scale(Vector3.one*Scale);
            var screen=new Rect(0,0,Width,Height);
            if(page==Page.Game)Paint(screen,new Color(0,0,0,fade/.48f));
            else if(page==Page.Ending)Ending();
            else
            {
                if(!InTitle)Paint(screen,new Color(.006f,.016f,.021f,paused?.64f:.93f));
                Paint(screen,Color.white,veil);
                if(page==Page.Controls || page==Page.Settings || page==Page.Credits || page==Page.Confirm)
                    Paint(screen,new Color(.011f,.02f,.026f,.54f));
                Details();
                Choices();
            }
            GUI.color=tint;
            GUI.matrix=matrix;
            return true;
        }
    }
}
