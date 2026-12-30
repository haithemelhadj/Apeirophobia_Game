using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    public sealed class LibraryRoutes : MonoBehaviour
    {
        public BoxCollider[] bins;
        public Transform[] bridges;
        public Renderer[] nearShelves;
        public Renderer coverShelf, secondShelf;
        public GameObject clasp, scrap;
        public Light clueLight;
        public AudioSource mechanism;
        public AudioClip tick, wrong;

        public bool HasStrip { get; private set; }
        public bool Reading { get; private set; }
        public bool Dialling { get; private set; }
        public string Prompt { get; private set; }
        public Vector3? PromptPoint { get; private set; }
        readonly int[] wheels = new int[3];
        int column;
        float rejected;
        bool swapped;
        MaterialPropertyBlock cutaway;
        Renderer[] obstacles;
        float[] fades;
        static readonly int Cutaway = Shader.PropertyToID("_Cutaway");

        static readonly int ShelfWindow = Shader.PropertyToID("_ShelfWindow");

        // The tall shelf and the low bin trade sides on the second traversal.
        // Fade only the object between the lens and the player.
        public void ShowPath(Transform camera,Vector3 pos,float dt)
        {
            Vector3 eye = camera.position;
            Vector3 toPlayer = pos + Vector3.up * .45f - eye;
            var ray = new Ray(eye,toPlayer);
            for (int i = 0; i < obstacles.Length; i++)
            {
                var obstacle = obstacles[i];
                if (fades[i] == 0 && Mathf.Abs(pos.z - obstacle.transform.position.z) > 5) continue;
                Bounds bounds = obstacle.bounds;
                bool island = i >= bins.Length*2;
                bounds.Expand(new Vector3(.04f,.24f,island ? 1.62f : .6f));
                bool crossing = !island && Mathf.Abs(pos.z - obstacle.transform.position.z) < .73f &&
                    Mathf.Abs(pos.x - obstacle.transform.position.x) < .72f;
                bool blocked = !crossing && bounds.IntersectRay(ray,out float at) &&
                               at < toPlayer.magnitude - .13f;
                float t = Mathf.MoveTowards(fades[i],blocked ? (island ? 1 : .93f) : 0,dt*7);
                if (t == fades[i] && (!island || t == 0)) continue;
                fades[i] = t;
                cutaway.SetFloat(Cutaway,t);
                cutaway.SetVector(ShelfWindow,island ? new Vector4(pos.x,pos.y+.49f,pos.z,1) : Vector4.zero);
                obstacle.SetPropertyBlock(cutaway);
            }
        }

        public void ResetPuzzle()
        {
            if (obstacles == null)
            {
                cutaway = new MaterialPropertyBlock();
                obstacles = new Renderer[bins.Length * 2 + 2];
                obstacles[obstacles.Length-2] = coverShelf;
                obstacles[obstacles.Length-1] = secondShelf;
                fades = new float[obstacles.Length];
                for (int i=0;i<bins.Length;i++)
                {
                    obstacles[2*i] = bins[i].GetComponent<Renderer>();
                    obstacles[2*i+1] = bridges[i].GetComponent<Renderer>();
                }
            }
            for (int i=0;i<obstacles.Length;i++)
            {
                fades[i] = 0;
                obstacles[i].SetPropertyBlock(null);
            }
            mechanism.Stop();
            HasStrip = Reading = Dialling = false;
            column = 0;
            rejected = 0;
            System.Array.Clear(wheels,0,3);
            clasp.SetActive(true);
            scrap.SetActive(true);
            clueLight.enabled = true;
            Prompt = null;
            Swap(false);
        }

        public void SetView(bool side)
        {
            foreach (var part in nearShelves) part.forceRenderingOff = side;
        }

        // The same bay is crossed twice. On the second pass the low and high
        // routes have exchanged places, out of sight during the corridor fold.
        void Swap(bool reverse)
        {
            if (swapped == reverse) return;
            swapped = reverse;
            float x = bins[1].transform.position.x;
            var shift = Vector3.right * (2*x);
            bins[1].transform.position -= shift;
            bridges[1].position += shift;
            Physics.SyncTransforms();
        }

        public bool Traverse(Vector3 pos, Keyboard keys, TheoContact hands, TheoMotor motor,
            ClosedStacks.Passage passage)
        {
            Prompt = null;
            PromptPoint = null;
            if (passage == ClosedStacks.Passage.Returned) Swap(true);
            if (hands.Busy) return false;
            for (int i=0;i<bins.Length;i++)
            {
                var bin = bins[i];
                Vector3 d = pos - bin.transform.position;
                float gap = Mathf.Abs(d.z);
                if (gap > 1.25f) continue;
                bool under = Mathf.Abs(pos.x-bridges[i].position.x)<=.69f;
                if (!under && Mathf.Abs(d.x)>.69f) continue;
                PromptPoint = bin.bounds.center + Vector3.up*bin.bounds.extents.y;
                if (Mathf.Abs(d.x) <= .69f)
                {
                    if (gap < .53f) return false;
                    Prompt = motor.CrouchAmount > .05f ? "Stand to climb" : "Space    Climb over";
                    if (motor.CrouchAmount > .05f || keys == null || !keys.spaceKey.wasPressedThisFrame) return false;
                    hands.Vault(bin,-Mathf.Sign(d.z));
                    return true;
                }
                if (gap > .48f)
                {
                    PromptPoint = bridges[i].position + Vector3.up;
                    Prompt = "C    Slip underneath";
                }
            }
            return false;
        }

        public void TakeStrip()
        {
            HasStrip = Reading = true;
            scrap.SetActive(false);
            clueLight.enabled = false;
        }

        public void OpenLock()
        {
            Dialling = true;
            rejected = 0;
        }

        void Sound(AudioClip clip,float level)
        {
            mechanism.pitch = .94f + .05f * column;
            mechanism.PlayOneShot(clip,level);
        }

        public bool Inspect(Keyboard keys, out bool unlocked)
        {
            unlocked = false;
            if (!Reading && !Dialling) return false;
            if (keys == null) return true;
            if (keys.escapeKey.wasPressedThisFrame || (Reading && keys.eKey.wasPressedThisFrame))
            {
                Reading = Dialling = false;
                return true;
            }
            if (!Dialling) return true;
            int select = (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame ? 1 : 0)
                       - (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            int spin = (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame ? 1 : 0)
                     - (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame ? 1 : 0);
            if (select != 0 || spin != 0)
            {
                column = (column + select + 3) % 3;
                wheels[column] = (wheels[column]+spin+10) % 10;
                Sound(tick,.45f);
                rejected = 0;
            }
            if (!keys.eKey.wasPressedThisFrame) return true;
            // 023 sits to Theo's left. The empty place, 014, is between them.
            if (wheels[0] == 3 && wheels[1] == 4 && wheels[2] == 1)
            {
                Sound(tick,.78f);
                unlocked = true;
                Dialling = false;
                clasp.SetActive(false);
            }
            else
            {
                Sound(wrong,.34f);
                rejected = Time.time + 1.28f;
            }
            return true;
        }

        internal void Draw(FoldedLetter paper, float w,float h) =>
            paper.DrawLock(w,h,Dialling ? wheels : null,column,Time.time < rejected);
    }
}
