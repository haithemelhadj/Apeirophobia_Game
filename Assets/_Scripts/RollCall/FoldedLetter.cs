using UnityEngine;

namespace Apeirophobia.RollCall
{
    // A folded scrap of exercise paper. Draw once so the grain and pencil marks
    // stay still while the player reads it at any resolution.
    internal sealed class FoldedLetter
    {
        const int W = 920, H = 536;
        readonly Texture2D paper, stationery;
        readonly Font hand;
        readonly bool ledger;
        GUIStyle ink, hint;

        public FoldedLetter(Font font, bool register = false)
        {
            hand = font;
            ledger = register;
            paper = new Texture2D(W, H, TextureFormat.RGBA32, true) {name = ledger ? "Library slip" : "Red thread"};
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
                if ((y-49)%52 < 2 && y>48) tint -= 16;
                if (x>67 && x<71) tint -= 22;
                pixels[(H-y-1)*W+x] = new Color32((byte)(216+tint),(byte)(188+tint),(byte)(139+tint),255);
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
            paper.SetPixels32(pixels);
            paper.Apply(true,true);
        }

        public void Draw(float w, float h, bool returned = false)
        {
            ink ??= new GUIStyle {font=hand, fontSize=39, alignment=TextAnchor.MiddleLeft};
            hint ??= new GUIStyle {font=hand, fontSize=28, alignment=TextAnchor.MiddleCenter};
            var matrix=GUI.matrix;
            Color old=GUI.color;
            GUI.color=new Color(.024f,.02f,.017f,.71f);
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
            float scale=Mathf.Min(w*.85f/W,h*.69f/H);
            GUI.matrix=Matrix4x4.TRS(new Vector3(w*.5f,h*.476f,0),Quaternion.Euler(0,0,-2.3f),Vector3.one*scale);
            GUI.color=new Color(0,0,0,.42f);
            GUI.DrawTexture(new Rect(-W/2+8,-H/2+12,W,H),paper);
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(-W/2,-H/2,W,H),paper);
            ink.normal.textColor=new Color(.18f,.125f,.087f);
            void Write(string line,int row,int x=104) =>
                GUI.Label(new Rect(x-W/2,45+52*row-H/2,590,66),line,ink);
            if (ledger)
            {
                Write("SCHOOL   LIBRARY",0);
                Write("The Nightingale",0,502);
                ink.fontSize=32;
                Write("Bed",2,119); Write("Borrower",2,262); Write("Returned",2,626);
                Write("021",3,118); Write("Theo Schulz",3,262); Write("12 Nov.",3,626);
                Write("023",4,118);
                ink.normal.textColor=new Color(.49f,.117f,.058f);
                Write(returned ? "12 Nov." : "Overdue",4,626);
                ink.fontSize=39;
                Write(returned ? "I heard you this time." : "I’ll read the left page.",6);
                if (!returned) Write("You read the right.",7);
            }
            else
            {
                Write("Theo,",0);
                Write("Pull the red loops in order.",1);
                Write("Boards, open window, moon.",2);
                ink.normal.textColor=new Color(.49f,.117f,.058f);
                Write("Send me the bird where",3);
                Write("the window is boarded up.",4);
                ink.normal.textColor=new Color(.18f,.125f,.087f);
                Write("I’ll knock twice.",6);
                Write("We’ll answer together.",7);
            }
            GUI.matrix=Matrix4x4.TRS(new Vector3(w*.5f,h*.894f,0),Quaternion.identity,Vector3.one*scale);
            hint.normal.textColor=new Color(1,.91f,.74f);
            GUI.Label(new Rect(-W/2,-30,W,60),ledger ? "E    Put back" : "E    Fold away                N    Read again",hint);
            GUI.matrix=matrix;
            GUI.color=old;
        }

        public void DrawLock(float width, float height, int[] wheels, int selected, bool jammed)
        {
            hint ??= new GUIStyle { font=hand, fontSize=28, alignment=TextAnchor.MiddleCenter };
            Matrix4x4 before = GUI.matrix;
            Color old = GUI.color;
            int size = hint.fontSize;
            void Fill(Rect rect,Color color)
            {
                GUI.color = color;
                GUI.DrawTexture(rect,Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            void Line(string value,float x,float y,float span,int points,Color tint)
            {
                hint.normal.textColor = tint;
                hint.fontSize = points;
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
            Line("THE NIGHTINGALE     /     Seating plan",-450,top+31,900,33,red);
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
                Line("E    Try clasp           Esc    Leave",-470,335,940,28,gold);
            }
            else Line("E    Keep the strip",-470,297,940,32,ivory);
            hint.fontSize = size;
            GUI.matrix = before;
            GUI.color = old;
        }

        public void Dispose()
        {
            Object.Destroy(paper);
            if (stationery) Object.Destroy(stationery);
        }
    }
}
