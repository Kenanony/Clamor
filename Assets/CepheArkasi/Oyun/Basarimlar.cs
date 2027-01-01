using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Kazanılan başarımların kaydı ve ekranda sırasını bekleyen bildirimler.</summary>
    public static class Basarimlar
    {
        static readonly HashSet<string> acik = new HashSet<string>(); static int tank = -1;
        /// <summary>Henüz gösterilmemiş bildirimler.</summary>
        public static readonly Queue<BasarimBilgi> Bekleyen = new Queue<BasarimBilgi>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Sifirla() { acik.Clear(); Bekleyen.Clear(); tank = -1; }

        public static bool Var(string k) => acik.Contains(k) || !Oturum.KayitKapali && PlayerPrefs.GetInt("clamor_b_" + k, 0) == 1;
        public static int Sayi { get { int n = 0; foreach (var b in BasarimTakip.Hepsi) if (Var(b.Kod)) n++; return n; } }
        static int Tank { get { if (tank < 0) tank = Oturum.KayitKapali ? 0 : PlayerPrefs.GetInt("clamor_b_say_tank", 0); return tank; } }

        /// <summary>Sayılan başarımlarda şu ana kadar yapılan.</summary>
        public static int Ilerleme(BasarimBilgi b) { if (Var(b.Kod)) return b.Hedef; if (b.Kod == "tank") return Mathf.Min(Tank, b.Hedef); int n = 0; if (b.Kod == "dort") for (int i = 0; i < 4; i++) if (Oturum.Bitti(i) > 0) n++; return n; }

        public static void Ver(string k)
        {
            var b = BasarimTakip.Bul(k); if (b == null || Var(k)) return; acik.Add(k); Bekleyen.Enqueue(b); if (!Oturum.KayitKapali) { PlayerPrefs.SetInt("clamor_b_" + k, 1); PlayerPrefs.Save(); }
            if (k != "komutan" && Sayi == BasarimTakip.Hepsi.Length - 1) Ver("komutan");
        }
        public static void TankSay() { tank = Tank + 1; if (!Oturum.KayitKapali) PlayerPrefs.SetInt("clamor_b_say_tank", tank); if (tank >= BasarimTakip.TankHedefi) Ver("tank"); }

        /// <summary>Kayıtlı ilerlemeden çıkan başarımlar; bu sürümden önce kazanılan bölümler de sayılır.</summary>
        public static void Denetle()
        {
            int n = 0; bool zor = false; for (int i = 0; i < 4; i++) { int b = Oturum.Bitti(i); if (b > 0) n++; if (b == 1 + (int)Zorluk.Zor) zor = true; }
            if (n > 0) Ver("zafer"); if (n == 4) Ver("dort"); if (zor) Ver("zor");
        }
        public static void Sil() { acik.Clear(); Bekleyen.Clear(); tank = 0; PlayerPrefs.DeleteKey("clamor_b_say_tank"); foreach (var b in BasarimTakip.Hepsi) PlayerPrefs.DeleteKey("clamor_b_" + b.Kod); }

        // ---------------- Bildirim ----------------

        /// <summary>Sağ altta bir süre duran kart; fareyi engellemez, sıradakini bekletir.</summary>
        public static void BildirimKur(VisualElement kok, System.Action cal)
        {
            VisualElement simdi = null;
            kok.schedule.Execute(() =>
            {
                if (simdi != null && simdi.panel == null) simdi = null; if (simdi != null || Bekleyen.Count == 0 || Pencere.Acik) return; var b = Bekleyen.Dequeue(); cal?.Invoke();
                var k = simdi = Stil.Kart(kok, 12f); k.pickingMode = PickingMode.Ignore; var s = k.style; s.position = Position.Absolute; s.right = 16f; s.bottom = 104f; s.width = 430f; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; Madalya(k, b, 66f, true);
                var y = new VisualElement(); y.pickingMode = PickingMode.Ignore; y.style.flexGrow = 1f; y.style.flexShrink = 1f; y.style.marginLeft = 14f; k.Add(y); Stil.Daktilo(y, "BAŞARIM KAZANILDI", 14f, Stil.Sari); Stil.Bas(y, b.Ad, 25f); Stil.Yaz(y, b.Aciklama, 15f, false, Stil.Soluk);
                Stil.Ac(k, 60f, 0f); k.BringToFront(); k.schedule.Execute(() => { s.opacity = 0f; s.translate = new Translate(60f, 0f); }).StartingIn(5200); k.schedule.Execute(() => { k.RemoveFromHierarchy(); simdi = null; }).StartingIn(5500);
            }).Every(200);
        }

        static void Madalya(VisualElement k, BasarimBilgi b, float boy, bool var)
        {
            var d = new VisualElement(); d.pickingMode = PickingMode.Ignore; var s = d.style; s.width = s.height = boy; s.flexShrink = 0f; s.alignItems = Align.Center; s.justifyContent = Justify.Center; Stil.Kose(d, boy / 2f); s.backgroundColor = var ? new Color(0.24f, 0.26f, 0.17f) : new Color(0.38f, 0.32f, 0.23f, 0.30f); Stil.Kenar(d, var ? new Color(0.80f, 0.60f, 0.24f) : new Color(0.38f, 0.30f, 0.20f, 0.45f), 4f); k.Add(d);
            Stil.Simge(d, var ? b.Simge : "kilit", boy * (var ? 0.58f : 0.42f), var ? Stil.Sari : new Color(0.34f, 0.27f, 0.18f, 0.75f));
        }

        // ---------------- Sayfa ----------------

        public static void Sayfa(VisualElement kok)
        {
            var u = Pencere.Ac(kok, 1560f, "BAŞARIMLAR", $"{Sayi} / {BasarimTakip.Hepsi.Length} kazanıldı"); var ic = Stil.Sira(u); ic.style.alignItems = Align.Stretch; string[] gruplar = { "İkmal", "Savaş", "Harekât", "Ustalık" };
            foreach (string g in gruplar)
            {
                var s = new VisualElement(); s.style.flexGrow = 1f; s.style.flexBasis = 0f; s.style.marginRight = g == gruplar[3] ? 0f : 12f; ic.Add(s); Stil.Bas(s, g.ToUpper(new System.Globalization.CultureInfo("tr-TR")), 21f, Stil.Sari).style.marginBottom = 4f;
                foreach (var b in BasarimTakip.Hepsi)
                {
                    if (b.Grup != g) continue; bool v = Var(b.Kod); var k = Stil.Kart(s, 10f); k.style.flexDirection = FlexDirection.Row; k.style.alignItems = Align.Center; k.style.height = 142f; k.style.marginBottom = 6f; Madalya(k, b, 64f, v);
                    var y = new VisualElement(); y.style.flexGrow = 1f; y.style.flexShrink = 1f; y.style.marginLeft = 13f; k.Add(y); Stil.Bas(y, b.Ad, 22f, v ? Stil.Yazi : Stil.Soluk); Stil.Yaz(y, b.Aciklama, 15.5f, false, v ? Stil.Yazi : Stil.Soluk);
                    if (v) Stil.Yaz(y, "Kazanıldı", 15f, true, Stil.Yesil).style.marginTop = 3f;
                    else if (b.Hedef > 1) { int n = Ilerleme(b); Stil.Cubuk(y, 9f, out var c); c.style.width = Length.Percent(100f * n / b.Hedef); c.style.backgroundColor = Stil.Kirmizi; Stil.Yaz(y, $"{n} / {b.Hedef}", 13.5f, false, Stil.Soluk); }
                }
            }
        }
    }
}
