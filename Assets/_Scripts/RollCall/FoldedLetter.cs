using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // A folded scrap of exercise paper. Draw once so the grain and pencil marks
    // stay still while the player reads it at any resolution.
    internal sealed class FoldedLetter
    {
        const int W = 920, H = 536;
        readonly Texture2D paper, stationery, backlit;
        readonly Font hand, print;
        readonly bool ledger;
        GUIStyle ink, hint;

        public FoldedLetter(Font font, Font typewriter, bool register = false)
        {
            hand = font;
            print = typewriter;
            ledger = register;
            paper = new Texture2D(W, H, TextureFormat.RGBA32, true) {name = ledger ? "Library slip" : "Under the rabbit"};
            Color32[] pixels = new Color32[W * H];
            var rng = new System.Random(21);
            for (int y = 0; y < H; ++y)
            for (int x = 0; x < W; ++x)
            {
                int rough = rng.Next(3);
                int edge = Mathf.Min(Mathf.Min(x, W-1-x), Mathf.Min(y, H-1-y));
                if (edge <= rough || x + y > W+H-55) continue;
                float fold = x-W*.5f + 2*Mathf.Sin(y*.037f);
                float crease = Mathf.Abs(fold) < 4 ? (fold < 0 ? -23 : 9) : 0;
                float tint = rng.Next(-7, 8) + 21*Mathf.PerlinNoise(x*.017f, y*.017f)
                    + crease - Mathf.Max(0, 24-edge) - 13*Mathf.Abs(fold)/W;
                if (x + y > W+H-80) tint -= 29;
                if (!ledger && (y-49)%52 < 2 && y>48) tint -= 22;
                if (ledger)
                {
                    tint += 11;
                    if (y==81 || y==84 || (y>486 && y<491)) tint-=60;
                    if (x<40 && (y-16)%44 < 10 && (x-23)*(x-23)+((y-16)%44-5)*((y-16)%44-5)<24) continue;
                }
                if (!ledger && x>67 && x<71) tint -= 35;
                pixels[(H-y-1)*W+x] = new Color32((byte)Mathf.Clamp(216+tint,0,255),(byte)(188+tint),(byte)((ledger?155:139)+tint),255);
            }

            Color32 pencil = new Color32(79,65,49,255);
            Color32 red = new Color32(150,52,31,255);
            void Line(int x1,int y1,int x2,int y2,Color32 color,int width=2)
            {
                int steps = Mathf.Max(Mathf.Abs(x2-x1),Mathf.Abs(y2-y1));
                for(int i=0;i<=steps;i++)
                {
                    float t = i/(float)steps;
                    int x = Mathf.RoundToInt(Mathf.Lerp(x1,x2,t)+Mathf.Sin(i*.13f));
                    int y = Mathf.RoundToInt(Mathf.Lerp(y1,y2,t)+Mathf.Cos(i*.16f));
                    for(int v=-width;v<=width;v++)
                    for(int u=-width;u<=width;u++)
                        if (rng.Next(10)>1) pixels[(H-1-y-v)*W+x+u] = color;
                }
            }
            if (ledger)
            {
                // Keep the seating plan free of the register's ink and crossed-out names.
                stationery = new Texture2D(W,H,TextureFormat.RGBA32,true) { name="Seating plan" };
                stationery.SetPixels32(pixels);
                stationery.Apply(true,true);
                Line(91,140,837,140,pencil,1);
                Line(91,328,837,328,pencil,1);
                Line(91,201,837,201,pencil,1);
                Line(91,260,837,260,pencil,1);
                Line(231,140,231,328,pencil,1);
                Line(598,140,598,328,pencil,1);
                // The second borrower's name has been erased. Only their number remains.
                for(int i=0;i<21;i++)
                {
                    int x=263+rng.Next(19);
                    int y=277+rng.Next(24);
                    Line(x,y,x+170+rng.Next(45),y+rng.Next(-9,8),new Color32(111,83,61,255),1);
                }
                Line(655,402,700,415,red);
                Line(700,415,734,370,red);Line(734,370,727,418,red);
                Line(727,418,777,402,red);Line(777,402,705,445,red);
                Line(705,445,655,402,red);Line(705,445,699,415,red);
                for(int x=705;x<861;x+=3)
                    Line(x,445+(int)(10*Mathf.Sin(x*.044f)),x+3,445+(int)(10*Mathf.Sin((x+3)*.044f)),red,1);
            }
            else
            {
                // Before the lantern is lifted the sketch barely shows through.
                paper.SetPixels32(pixels);
                // Three panes, with crossed boards like the window over bed 023.
                for(int i=0;i<=3;i++) Line(647+61*i,100,645+61*i,350,pencil,i%3==0?3:1);
                for(int i=0;i<=3;i++) Line(640,100+82*i,835,104+82*i,pencil,i%3==0?3:1);
                void Plank(int start,int end)
                {
                    Line(619,start,858,end,pencil,3);
                    Line(619,start+24,858,end+20,pencil,3);
                    Line(619,start,619,start+24,pencil);
                    Line(858,end,858,end+20,pencil);
                    Line(646,start+12,650,start+12,pencil);
                    Line(821,end+10,825,end+10,pencil);
                }
                Plank(135,278);
                Plank(285,183);
                // A red thread winds from the drawn bird to the sill.
                Line(510,385,550,397,pencil);Line(550,397,580,360,pencil);
                Line(580,360,572,401,pencil);Line(572,401,604,390,pencil);
                Line(604,390,554,425,pencil);Line(554,425,510,385,pencil);
                Line(550,397,554,425,pencil);Line(551,423,572,401,pencil);
                for(int x=554;x<766;x+=3)
                {
                    int Path(int n) => Mathf.RoundToInt(428-.00175f*(n-554)*(n-554)+12*Mathf.Sin((n-554)*.066f));
                    Line(x,Path(x),x+3,Path(x+3),red,1);
                }
            }
            if(!ledger)
            {
                backlit = new Texture2D(W,H,TextureFormat.RGBA32,true) {name="Through the letter"};
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int i=y*W+x;
                    if(pixels[i].a==0) continue;
                    float dx=(x-436)/466f, dy=(y-227)/370f;
                    float glow=Mathf.Clamp01(1-dx*dx-dy*dy);
                    Color c=pixels[i];
                    c.r*=.93f+.48f*glow;
                    c.g*=.83f+.46f*glow;
                    c.b*=.7f+.56f*glow;
                    pixels[i]=c;
                }
                backlit.SetPixels32(pixels);
                backlit.Apply(true,true);
            }
            else paper.SetPixels32(pixels);
            paper.Apply(true,true);
        }

        bool raised, clearText;
        float light;

        public void Lower()
        {
            raised = false;
            light = 0;
        }

        public void UpdateReading(Keyboard keys, bool canLight)
        {
            if (keys != null && keys.tabKey.wasPressedThisFrame) clearText = !clearText;
            if (canLight && keys != null && keys.lKey.wasPressedThisFrame) raised = !raised;
            light = Mathf.MoveTowards(light,raised ? 1 : 0,Time.unscaledDeltaTime*2.1f);
        }

        public void DrawScrap(float w,float h)
        {
            var matrix=GUI.matrix;
            float scale=Mathf.Min(w/1030f,h/770f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(w*.5f,h*.145f),Quaternion.Euler(0,0,-1.6f),Vector3.one*scale);
            GUI.DrawTextureWithTexCoords(new Rect(-380,-71,760,142),paper,new Rect(0,.705f,1,.295f));
            ink ??= new GUIStyle();
            ink.font=clearText?null:hand;
            ink.fontSize=clearText?31:40;
            ink.alignment=TextAnchor.MiddleCenter;
            ink.normal.textColor=new Color(.21f,.14f,.096f);
            GUI.Label(new Rect(-370,-64,740,75),"“You said you’d wait for me.”",ink);
            ink.normal.textColor=new Color(.49f,.117f,.058f);
            ink.fontSize=31;
            GUI.Label(new Rect(190,0,124,64),"021",ink);
            GUI.matrix=matrix;
        }

        public void Draw(float w, float h, bool returned = false)
        {
            ink ??= new GUIStyle();
            hint ??= new GUIStyle {font=hand, alignment=TextAnchor.MiddleCenter};
            var matrix=GUI.matrix;
            Color old=GUI.color;
            float amount=Mathf.SmoothStep(0,1,light);
            GUI.color=Color.Lerp(new Color(.012f,.016f,.021f,.77f),new Color(.115f,.052f,.018f,.75f),amount);
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
            float scale=Mathf.Min(w/1020f,h/766f);
            float angle=clearText ? 0 : ledger ? 1.2f : Mathf.Lerp(-2.4f,-.35f,amount);
            GUI.matrix=Matrix4x4.TRS(new Vector3(w*.5f,h*(.462f-amount*.019f)),Quaternion.Euler(0,0,angle),Vector3.one*scale);
            GUI.color=new Color(0,0,0,.53f);
            GUI.DrawTexture(new Rect(-451,-255,W,H),paper);
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(-460,-268,W,H),paper);
            if (backlit)
            {
                // Let the player see the impression of the pencil through the paper.
                GUI.color=new Color(1,1,1,Mathf.Lerp(.12f,1,amount));
                GUI.DrawTexture(new Rect(-460,-268,W,H),backlit);
                GUI.color=Color.white;
            }

            Color graphite=new Color(.17f,.12f,.075f);
            Color rust=new Color(.51f,.105f,.064f);
            Color green=new Color(.13f,.23f,.18f);
            void Write(string value,int x,int y,int size,Color color,bool typed=false,int width=585)
            {
                ink.font=clearText ? null : typed ? print : hand;
                ink.fontSize=clearText ? Mathf.Min(32,size) : size;
                ink.alignment=TextAnchor.MiddleLeft;
                ink.normal.textColor=color;
                GUI.Label(new Rect(x-460,y-268,width,60),value,ink);
            }
            if(ledger)
            {
                Write("SCHOOL LIBRARY",90,28,36,green,true);
                Write("LOANS",700,28,30,green,true);
                Write("The Nightingale",90,81,41,graphite);
                Write("BED",107,145,28,green,true);
                Write("BORROWER",256,145,28,green,true);
                Write("RETURNED",621,145,28,green,true);
                Write("021",108,201,33,graphite,true);
                Write("Theo Schulz",256,201,35,graphite,true);
                Write("12 Nov.",626,201,32,graphite,true);
                Write("023",108,264,33,graphite,true);
                if(returned) Write("12 Nov.",626,264,32,rust,true);
                else
                {
                    var card=GUI.matrix;
                    // Rotate in the card's coordinates, including on scaled game views.
                    var pivot = new Vector3(255,24,0);
                    GUI.matrix = card * Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,-3),Vector3.one)
                        * Matrix4x4.Translate(-pivot);
                    GUI.color=new Color(rust.r,rust.g,rust.b,.79f);
                    GUI.DrawTexture(new Rect(160,-1,190,3),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(160,48,190,3),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(160,-1,3,52),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(347,-1,3,52),Texture2D.whiteTexture);
                    GUI.color=Color.white;
                    Write("OVERDUE",642,262,32,rust,true);
                    GUI.matrix=card;
                }
                Write(returned ? "I heard you this time." : "I’ll read the left page.",95,354,41,rust);
                if(!returned) Write("You read the right.",97,410,41,rust);
            }
            else
            {
                Write("Theo,",99,34,44,graphite);
                Write("I knew you’d remember",97,91,42,graphite);
                Write("who kept our key.",102,144,42,graphite);
                // The reverse side only resolves in transmitted light. Clear type
                // follows the same reveal so changing fonts cannot skip the clue.
                float opacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.88f,amount));
                if(opacity>0)
                {
                    rust.a=graphite.a=opacity;
                    Write("Send me the bird where",98,246,40,rust);
                    Write("the window is boarded up.",97,297,40,rust);
                    Write("One knock here.",99,363,40,graphite);
                    Write("One beyond the door.",98,416,40,graphite);
                }
            }
            GUI.matrix=Matrix4x4.TRS(new Vector3(w*.5f,h*.894f),Quaternion.identity,Vector3.one*scale);
            hint.font=clearText?null:hand;
            hint.fontSize=clearText?25:31;
            hint.normal.textColor=new Color(1,.92f,.76f);
            string type=clearText?"Tab   Original":"Tab   Read clearly";
            string lift=raised?"L   Lower letter":"L   Hold to lantern";
            GUI.Label(new Rect(-495,-35,990,70),ledger ? "E   Put back           "+type :
                lift+"          "+type+"          E   Fold away",hint);
            GUI.matrix=matrix;
            GUI.color=old;
        }

        public void DrawLock(float width, float height, int[] wheels, int selected, bool jammed)
        {
            hint ??= new GUIStyle { font=hand, fontSize=28, alignment=TextAnchor.MiddleCenter };
            Matrix4x4 before = GUI.matrix;
            Color old = GUI.color;
            int size = hint.fontSize;
            hint.font = clearText ? null : hand;
            void Fill(Rect rect,Color color)
            {
                GUI.color = color;
                GUI.DrawTexture(rect,Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            void Line(string value,float x,float y,float span,int points,Color tint)
            {
                hint.normal.textColor = tint;
                hint.fontSize = clearText ? Mathf.RoundToInt(points*.82f) : points;
                GUI.Label(new Rect(x,y,span,points*1.58f),value,hint);
            }
            var gold = new Color(.94f,.76f,.48f);
            var brown = new Color(.18f,.1f,.056f);
            var red = new Color(.53f,.1f,.05f);
            var ivory = new Color(1,.93f,.75f);
            Fill(new Rect(0,0,width,height),new Color(.012f,.012f,.018f,.77f));
            float scale = Mathf.Min(width/1090f,height/822f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(width*.5f,height*.5f),Quaternion.identity,Vector3.one*scale);
            float top = wheels == null ? -258 : -368;
            GUI.DrawTexture(new Rect(-460,top,920,536),stationery);
            hint.font = clearText ? null : print;
            Line("THE NIGHTINGALE    /    SEATING PLAN",-450,top+20,900,31,new Color(.13f,.23f,.18f));
            hint.font = clearText ? null : hand;
            Line("Save the empty place between us.",-450,top+122,900,44,brown);
            Line("I’ll sit on your left, Theo.",-450,top+187,900,44,brown);
            Line("023",201,top+244,160,41,red);
            Line("014    Empty        021    Theo        023    Overdue",-450,top+334,900,30,brown);
            Line("The clasp takes the last digit of each bed, left to right.",-450,top+387,900,29,red);
            if (wheels != null)
            {
                Fill(new Rect(-213,98,426,171),new Color(.38f,.23f,.105f));
                Fill(new Rect(-207,104,414,159),new Color(.076f,.055f,.048f));
                for (int i=0;i<3;i++)
                {
                    float x = -119+i*119;
                    Fill(new Rect(x-48,121,96,126),i==selected ? gold : new Color(.23f,.2f,.165f));
                    Fill(new Rect(x-43,126,86,116),new Color(.112f,.137f,.14f));
                    Line(wheels[i].ToString(),x-43,130,86,66,i==selected ? ivory : gold);
                }
                Line(jammed ? "The clasp holds." : "A / D    Select          W / S    Turn",-470,282,940,30,ivory);
                Line("E    Try clasp       Esc    Leave       Tab    Change type",-470,335,940,28,gold);
            }
            else Line("E    Keep the strip           Tab    Change type",-470,297,940,32,ivory);
            hint.fontSize = size;
            GUI.matrix = before;
            GUI.color = old;
        }

        public void Dispose()
        {
            Object.Destroy(paper);
            if (backlit) Object.Destroy(backlit);
            if (stationery) Object.Destroy(stationery);
        }
    }
}
