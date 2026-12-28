using UnityEngine;

namespace Apeirophobia.RollCall
{
    // One authored room. The next and previous copies meet it at identical doorways.
    public sealed class DormitoryPass : MonoBehaviour
    {
        public GameObject firstBed;
        public GameObject secondBed;
        public Transform theoBed;
        public GameObject exitLight;
        public GameObject[] echoes;

        public Renderer[] nearWall;
        public Renderer[] stageLights;

        public Transform pendulum;
        public Transform paperBirds;
        public GameObject waitingChair;
        public GameObject abandonedShoes;

        Light morning;
        float brightness;
        Renderer shaft;
        MaterialPropertyBlock sunlight;
        static readonly int Amount = Shader.PropertyToID("_Amount");
        float lastAmount = -1;

        void Awake()
        {
            morning = exitLight.GetComponentInChildren<Light>(true);
            shaft = exitLight.GetComponentInChildren<MeshRenderer>(true);
            sunlight = new MaterialPropertyBlock();
            if (morning) brightness = morning.intensity;
        }

        public void Daybreak(float amount)
        {
            if (lastAmount == amount) return;
            lastAmount = amount;
            if (morning) morning.intensity = brightness * amount;
            if (shaft)
            {
                sunlight.SetFloat(Amount, amount);
                shaft.SetPropertyBlock(sunlight);
            }
        }

        public void Swing(float angle, float sway = 0)
        {
            if (paperBirds) paperBirds.localRotation = Quaternion.Euler(angle * .16f + sway, angle * .47f, 0);
            if (pendulum) pendulum.localRotation = Quaternion.Euler(angle, 0, 0);
        }

        public void SetSideView(bool active)
        {
            foreach (var part in nearWall)
                if (part) part.forceRenderingOff = active;
            foreach (var part in stageLights)
                if (part) part.forceRenderingOff = !active;
        }

        public void Show(int pass, bool remembered)
        {
            firstBed.SetActive(pass <= 0);
            secondBed.SetActive(pass <= 1);
            if (waitingChair) waitingChair.SetActive(pass >= 1);
            if (abandonedShoes) abandonedShoes.SetActive(pass >= 2);
            exitLight.SetActive(remembered);
            foreach (var echo in echoes)
                echo.SetActive(remembered);
        }
    }
}