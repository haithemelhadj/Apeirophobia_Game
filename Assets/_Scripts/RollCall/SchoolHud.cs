using UnityEngine;

namespace Apeirophobia.RollCall
{
    // One set of paper and pencil marks per run. The inventory is always read
    // directly from the puzzle owners, including on a restart or a patrol catch.
    internal sealed class SchoolHud
    {
        readonly Texture2D tag, pin, shadow, tick;
        readonly Texture2D train, top, boat, key, letter, bird, book;
        readonly Font print, hand;
        GUIStyle number, action, shortcut;
        static readonly Color Ivory = new Color(1,.94f,.8f);
        static readonly Color Graphite = new Color(.17f,.13f,.09f);
        static readonly Color Rust = new Color(.55f,.115f,.055f);

        public SchoolHud(Font print, Font hand)
        {
            this.print = print;
            this.hand = hand;
            var rng = new System.Random(21);
            tag = Sheet(480,106,(x,y)=>{
                float d = Mathf.Min(Mathf.Min(x,479-x), Mathf.Min(y,105-y));
                float r = Mathf.Sqrt((x-41)*(x-41)+(y-53)*(y-53));
                if (x+d < 24 || d < rng.Next(4) || r < 10) return Color.clear;
                float grain = (.5f-(float)rng.NextDouble())*.13f+.15f*Mathf.PerlinNoise(x*.075f,y*.08f);
                float shade = grain - .2f*Mathf.Clamp01(1-d/11);
                Color stock = new Color(.78f+shade,.66f+shade,.46f+shade);
                if (r<17) return Color.Lerp(new Color(.23f,.13f,.05f),stock,r<14?.45f:.05f);
                if ((y<13 || y>92) && x>44 && x<470 && d>9) return Color.Lerp(stock,Rust,.73f);
                if (x>=163 && x<=165 && y%13<7) return Graphite;
                if (x+y*.14f>409 && x+y*.14f<420) return Color.Lerp(stock,Graphite,.12f);
                return stock;
            });
            shadow = Sheet(256,96,(x,y)=>new Color(.016f,.018f,.023f,
                .83f*Mathf.SmoothStep(1,0,Mathf.InverseLerp(72,255,x))*Mathf.SmoothStep(1,0,y/95f)));
            pin = Sheet(96,112,(x,y)=>{
                float dx=x-48, dy=y-66;
                float a=Mathf.Atan2(dy,dx);
                float r=Mathf.Sqrt(dx*dx+dy*dy)+Mathf.Sin(5*a)+.65f*Mathf.Sin(11*a);
                if (r<39) return new Color(.065f,.06f,.06f,.86f);
                if (r<42 || (a>0 && r>44 && r<45.5f) ||
                    (y>4 && y<19 && Mathf.Abs(Mathf.Abs(dx)-(y-4)*1.13f)<3))
                    return new Color(1,.94f,.78f,.7f+.3f*(float)rng.NextDouble());
                return Color.clear;
            });
            tick=Sketch(9,19,26,8,57,54);
            train=Sketch(5,18,5,49,30,49,30,37,56,37,56,18,5,18,-1,-1,1,50,33,50,
                -1,-1,13,30,13,41,22,41,22,30,13,30,-1,-1,43,37,43,46,50,46,50,37,
                -1,-1,12,17,9,10,14,5,21,6,24,12,20,18,-1,-1,37,17,34,10,39,5,46,6,49,12,45,18);
            top=Sketch(30,4,28,11,11,22,6,33,12,41,26,45,26,55,35,55,35,45,50,41,56,33,51,23,34,11,30,4,
                -1,-1,9,34,23,30,38,30,54,34,-1,-1,13,25,30,22,49,25);
            boat=Sketch(3,19,58,19,48,6,15,7,3,19,-1,-1,34,20,34,57,9,25,34,25,-1,-1,40,43,54,25,40,25,40,43);
            key=Sketch(25,37,12,36,6,43,8,54,20,59,29,51,25,37,52,10,57,16,50,22,45,17,40,22,45,27);
            bird=Sketch(4,40,25,34,42,56,40,32,58,40,28,9,4,40,28,20,58,40,-1,-1,25,34,28,9,-1,-1,28,20,42,56);
            letter=Sketch(9,55,51,55,51,17,40,6,9,6,9,55,-1,-1,40,6,40,17,51,17,
                -1,-1,17,43,42,43,-1,-1,17,33,40,33,-1,-1,17,23,30,23);
            book=Sketch(30,8,16,15,4,15,4,52,19,51,30,45,44,51,57,52,57,15,43,15,30,8,30,45);
        }

        static Texture2D Sheet(int w,int h,System.Func<int,int,Color> sample)
        {
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) pixels[y*w+x]=sample(x,y);
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        static Texture2D Sketch(params int[] points)
        {
            var map=new bool[64,64];
            for(int i=2;i<points.Length;i+=2)
            {
                if(points[i-2]<0 || points[i]<0) continue;
                for(int j=0;j<=64;j++)
                {
                    int x=Mathf.RoundToInt(Mathf.Lerp(points[i-2],points[i],j/64f));
                    int y=Mathf.RoundToInt(Mathf.Lerp(points[i-1],points[i+1],j/64f));
                    for(int u=-2;u<=2;u++) for(int v=-2;v<=2;v++)
                        if(u*u+v*v<6) map[Mathf.Clamp(x+u,0,63),Mathf.Clamp(y+v,0,63)]=true;
                }
            }
            return Sheet(64,64,(x,y)=>map[x,y]?Color.white:Color.clear);
        }

        static void Paint(Texture texture,Rect area,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTexture(area,texture);
            GUI.color=Color.white;
        }

        public void Draw(RollCall game,PaperSignal signal,string prompt,Vector3? point)
        {
            bool pocket=signal.Stage<=PaperSignal.Chapter.Carrying;
            var library=game.library;
            bool loans=game.Answered && library.Stage<=LibraryThreshold.Chapter.Carrying && library.routes.HasStrip;
            if (!pocket && !loans && string.IsNullOrEmpty(prompt)) return;
            float w=Screen.width,h=Screen.height;
            float s=Mathf.Min(w/1000f,h/620f);
            var matrix=GUI.matrix;
            var tint=GUI.color;
            number ??=new GUIStyle{font=print,fontSize=25,alignment=TextAnchor.MiddleCenter};
            action ??=new GUIStyle{font=hand,fontSize=22,alignment=TextAnchor.MiddleLeft};
            shortcut ??=new GUIStyle{font=hand,fontSize=28,alignment=TextAnchor.MiddleCenter};
            bool hasText=!string.IsNullOrEmpty(prompt);
            GUI.matrix=Matrix4x4.TRS(new Vector3(0,h,0),Quaternion.identity,Vector3.one*s);
            Paint(shadow,new Rect(0,-171,860,171),Color.white);
            if(hasText)
            {
                action.normal.textColor=Color.black;
                GUI.Label(new Rect(29,-49,925,42),prompt,action);
                action.normal.textColor=Ivory;
                GUI.Label(new Rect(28,-51,925,42),prompt,action);
            }
            GUI.matrix=Matrix4x4.TRS(new Vector3(24*s,h-(hasText?105:80)*s,0),Quaternion.Euler(0,0,-1.7f),Vector3.one*s);
            Paint(tag,new Rect(2,4,218,48),new Color(0,0,0,.7f));
            Paint(tag,new Rect(0,0,218,48),Color.white);
            number.normal.textColor=Graphite;
            GUI.Label(new Rect(26,1,47,46),"021",number);
            void Item(Texture2D icon,int slot,bool collected)
            {
                var area=new Rect(83+slot*33,9,29,29);
                Paint(icon,area,collected?Graphite:new Color(.22f,.15f,.09f,.38f));
                if(collected) Paint(tick,new Rect(area.x+14,area.y+14,19,19),Rust);
            }
            var things=game.keepsakes;
            if (pocket && signal.Stage==PaperSignal.Chapter.Sealed)
            {
                Item(train,0,things.treasures[0].taken);
                Item(top,1,things.treasures[1].taken);
                Item(boat,2,things.treasures[2].taken);
                if(things.HasKey) Item(key,3,true);
            }
            else if(pocket)
            {
                Item(letter,0,true);
                if(signal.Carrying) Item(bird,1,true);
            }
            else if(loans)
            {
                Item(letter,0,true);
                if(library.Stage==LibraryThreshold.Chapter.Carrying) Item(book,1,true);
            }
            else
            {
                number.fontSize=16;
                GUI.Label(new Rect(78,0,132,48),"T. SCHULZ",number);
                number.fontSize=25;
            }
            GUI.matrix=matrix;
            GUI.color=tint;
            if(!point.HasValue || !hasText) return;
            Vector3 pixel=game.view.WorldToScreenPoint(point.Value);
            if(pixel.z<=0 || pixel.x<0 || pixel.x>w || pixel.y<0 || pixel.y>h) return;
            string keyName=prompt.StartsWith("E ")?"E":prompt.StartsWith("Space ")?"Space":
                prompt.StartsWith("Hold F ")?"F":prompt.StartsWith("C ")?"C":null;
            if(keyName==null) return;
            float size=keyName=="Space"?64:46;
            float left=Mathf.Clamp(pixel.x-size*s*.5f,4,w-size*s-4);
            float topY=Mathf.Clamp(h-pixel.y-(size*1.18f+10)*s,4,h-size*1.2f*s);
            GUI.matrix=Matrix4x4.TRS(new Vector3(left,topY,0),Quaternion.identity,Vector3.one*s);
            Paint(pin,new Rect(0,0,size,size*112/96),Color.white);
            shortcut.fontSize=keyName=="Space"?19:28;
            shortcut.normal.textColor=Ivory;
            GUI.Label(new Rect(0,-2,size,size),keyName,shortcut);
            GUI.matrix=matrix;
            GUI.color=tint;
        }

        public void Dispose()
        {
            foreach(var t in new[]{tag,pin,shadow,tick,train,top,boat,key,letter,bird,book})
                Object.Destroy(t);
        }
    }
}
