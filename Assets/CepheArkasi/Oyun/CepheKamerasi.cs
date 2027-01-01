using UnityEngine;
using UnityEngine.InputSystem;

namespace CepheArkasi.Oyun
{
    /// <summary>Dar açılı kamera. WASD, ekran kenarı ya da orta tuşla gezinir, tekerlekle yaklaşır; yaklaştıkça bakış yatıklaşır.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CepheKamerasi : MonoBehaviour
    {
        public Vector3 hedef = new Vector3(0f, 6f, -40f);
        public float mesafe = 1050f;
        [SerializeField] Vector2 mesafeSiniri = new Vector2(70f, 1250f);
        float istenen; Vector3 istenenHedef;
        Terrain arazi;

        void Awake() { istenen = mesafe; istenenHedef = hedef; arazi = Terrain.activeTerrain; }

        public void Git(Vector3 p, float uzaklik) { istenenHedef = new Vector3(p.x, 0f, p.z); istenen = uzaklik; }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            Vector2 h = Vector2.zero;
            var k = Keyboard.current;
            if (k != null && !Pencere.Acik)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) h.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) h.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) h.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) h.x -= 1f;
            }
            h *= 0.55f * mesafe * dt;
            var f = Mouse.current;
            if (f != null && Application.isFocused && !Pencere.Acik)
            {
                if (f.middleButton.isPressed) h -= f.delta.ReadValue() * mesafe * 0.00042f;
                float t = f.scroll.ReadValue().y;
                if (Mathf.Abs(t) > 0.01f && !OyunArayuzu.FareArayuzde) istenen *= t > 0f ? 0.86f : 1.16f;
            }
            istenenHedef += new Vector3(h.x, 0f, h.y);
            float genis = Mathf.InverseLerp(mesafeSiniri.y, mesafeSiniri.x, istenen);
            istenenHedef.x = Mathf.Clamp(istenenHedef.x, Mathf.Lerp(-120f, -440f, genis), Mathf.Lerp(120f, 440f, genis));
            istenenHedef.z = Mathf.Clamp(istenenHedef.z, Mathf.Lerp(-70f, -330f, genis), Mathf.Lerp(40f, 330f, genis));
            istenen = Mathf.Clamp(istenen, mesafeSiniri.x, mesafeSiniri.y);
            float y = 1f - Mathf.Exp(-9f * dt);
            mesafe = Mathf.Lerp(mesafe, istenen, y);
            hedef = Vector3.Lerp(hedef, istenenHedef, y);
            Yerlestir();
        }

        public void Yerlestir()
        {
            float yak = Mathf.InverseLerp(500f, 80f, mesafe);
            var q = Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(50f, 33f, yak), 13f, Mathf.InverseLerp(150f, 72f, mesafe)), 0f, 0f);
            Vector3 p = hedef; if (arazi != null) p.y = Mathf.Lerp(6f, Mathf.Max(0f, arazi.SampleHeight(hedef) + arazi.transform.position.y), yak);
            Vector3 k = p - q * Vector3.forward * mesafe;
            if (arazi != null) k.y = Mathf.Max(k.y, arazi.SampleHeight(k) + arazi.transform.position.y + Mathf.Lerp(12f, 17f, Mathf.InverseLerp(150f, 72f, mesafe)));
            q = Quaternion.LookRotation(p + Vector3.up * (mesafe * 0.03f) - k);
            transform.SetPositionAndRotation(k, q);
        }
    }
}
