using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CepheArkasi.Oyun
{
    /// <summary>Dar açılı kamera. WASD ya da orta tuşla gezinir, tekerlekle yaklaşır; yaklaştıkça bakış yatıklaşır. Alt basılıyken fareyle serbestçe etrafa bakılır, B üsse döner.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CepheKamerasi : MonoBehaviour
    {
        /// <summary>Alt basılı: fare bakışı döndürür, haritaya tıklanmaz.</summary>
        public static bool SerbestBakis { get; private set; }
        public Vector3 hedef = new Vector3(0f, 6f, -40f);
        public float mesafe = 1050f;
        static readonly Vector2 Sinir = new Vector2(70f, 1700f);
        float istenen; Vector3 istenenHedef;
        Terrain arazi; OyunYoneticisi oyun; Func<Vector3?> izlenen; float ekY, aci, izAci, yaw, dik, istYaw, istDik;
        /// <summary>Bir birliği izliyor mu.</summary>
        public bool Izliyor => izlenen != null;
        public float Yaw => yaw; public float Dik => dik;

        void Awake() { istenen = mesafe; istenenHedef = hedef; arazi = Terrain.activeTerrain; }
        void OnDisable() => Birak();
        void OnApplicationFocus(bool v) { if (!v) Birak(); }
        void Birak() { if (!SerbestBakis) return; SerbestBakis = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        public void Git(Vector3 p, float uzaklik) { izlenen = null; istenenHedef = new Vector3(p.x, 0f, p.z); istenen = uzaklik; }
        /// <summary>Yakınlığı bozmadan başka yere bakar.</summary>
        public void Kaydir(Vector3 p) { izlenen = null; istenenHedef = new Vector3(p.x, 0f, p.z); }
        /// <summary>Oyuncu kamerayı oynatana kadar hareketli bir birliği izler.</summary>
        public void Izle(Func<Vector3?> yer, float uzaklik, float egim = 36f) { if (!(yer() is Vector3 p)) return; Git(p, uzaklik); izlenen = yer; izAci = egim; }
        /// <summary>Üssün ortasına, depo ile havaalanının arasına bakar.</summary>
        public void Use() { if (oyun == null) oyun = FindAnyObjectByType<OyunYoneticisi>(); if (oyun != null) Git(UsOrtasi(oyun), 760f); }
        public static Vector3 UsOrtasi(OyunYoneticisi o) => (o.Harita.depo.V + o.Harita.meydan.V) / 2f;
        public void TumHarita() => Git(new Vector3(0f, 0f, -150f), Sinir.y);

        void Serbest(Keyboard k, Mouse f, float dt)
        {
            bool bas = k != null && k.altKey.isPressed && !Pencere.Acik && Application.isFocused | Deneme.Acik;
            if (bas && !SerbestBakis) { SerbestBakis = true; if (!Deneme.Acik) Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; } else if (!bas) Birak();
            if (SerbestBakis && f != null) { Vector2 d = f.delta.ReadValue(); istYaw += d.x * 0.11f; istDik -= d.y * 0.09f; float e = transform.eulerAngles.x; if (e > 180f) e -= 360f; istDik = Mathf.Clamp(istDik, -40f - (e - dik), 86f - (e - dik)); }
            // Bırakınca en kısa yoldan kuzeye döner.
            else if (!SerbestBakis) { istYaw = istDik = 0f; yaw = Mathf.DeltaAngle(0f, yaw); }
            float y = 1f - Mathf.Exp(-(SerbestBakis ? 22f : 7f) * dt); yaw = Mathf.Lerp(yaw, istYaw, y); dik = Mathf.Lerp(dik, istDik, y);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            Vector2 h = Vector2.zero;
            var k = Keyboard.current; var f = Mouse.current; Serbest(k, f, dt);
            if (k != null && !Pencere.Acik)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) h.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) h.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) h.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) h.x -= 1f;
                if (k.bKey.wasPressedThisFrame || k.homeKey.wasPressedThisFrame) Use();
            }
            h *= 0.55f * mesafe * dt;
            if (f != null && Application.isFocused && !Pencere.Acik)
            {
                if (f.middleButton.isPressed && !SerbestBakis) h -= f.delta.ReadValue() * mesafe * 0.00042f;
                float t = f.scroll.ReadValue().y;
                if (Mathf.Abs(t) > 0.01f && !OyunArayuzu.FareArayuzde) istenen *= t > 0f ? 0.86f : 1.16f;
            }
            if (h.sqrMagnitude > 0f) izlenen = null;
            istenenHedef += Quaternion.Euler(0f, yaw, 0f) * new Vector3(h.x, 0f, h.y); istenen = Mathf.Clamp(istenen, Sinir.x, Sinir.y);
            float ist = 0f;
            if (izlenen != null) { if (izlenen() is Vector3 p) { istenenHedef = new Vector3(Mathf.Clamp(p.x, -690f, 690f), 0f, Mathf.Clamp(p.z, -830f, 690f)); if (arazi != null) ist = Mathf.Max(0f, p.y - Mathf.Max(0f, arazi.SampleHeight(p) + arazi.transform.position.y) - 3f); } else izlenen = null; }
            else
            {
                float genis = Mathf.InverseLerp(Sinir.y, Sinir.x, istenen);
                istenenHedef.x = Mathf.Clamp(istenenHedef.x, Mathf.Lerp(-130f, -560f, genis), Mathf.Lerp(130f, 560f, genis));
                istenenHedef.z = Mathf.Clamp(istenenHedef.z, Mathf.Lerp(-380f, -770f, genis), Mathf.Lerp(40f, 380f, genis));
            }
            float y = 1f - Mathf.Exp(-9f * dt);
            mesafe = Mathf.Lerp(mesafe, istenen, y); ekY = Mathf.Lerp(ekY, ist, y); aci = Mathf.Lerp(aci, izlenen != null ? izAci : 0f, y);
            hedef = Vector3.Lerp(hedef, istenenHedef, y);
            Yerlestir();
        }

        public void Yerlestir()
        {
            float yak = Mathf.InverseLerp(500f, 80f, mesafe);
            // Birlik izlenirken evlerin üstünden bakar.
            var q = Quaternion.Euler(Mathf.Max(aci, Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(50f, 58f, Mathf.InverseLerp(1100f, 1700f, mesafe)), 33f, yak), 13f, Mathf.InverseLerp(150f, 72f, mesafe))), 0f, 0f);
            Vector3 p = hedef; if (arazi != null) p.y = Mathf.Lerp(6f, Mathf.Max(0f, arazi.SampleHeight(hedef) + arazi.transform.position.y), yak); p.y += ekY;
            Vector3 k = p - q * Vector3.forward * mesafe;
            if (arazi != null) k.y = Mathf.Max(k.y, arazi.SampleHeight(k) + arazi.transform.position.y + Mathf.Lerp(12f, 17f, Mathf.InverseLerp(150f, 72f, mesafe)));
            q = Quaternion.LookRotation(p + Vector3.up * (mesafe * 0.03f) - k);
            if (yaw != 0f || dik != 0f) { float e = q.eulerAngles.x; if (e > 180f) e -= 360f; q = Quaternion.Euler(e + dik, yaw, 0f); }
            transform.SetPositionAndRotation(k, q);
        }
    }
}
