using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    public sealed class BasarimBilgi { public string Kod, Ad, Aciklama, Simge, Grup; public int Hedef = 1; }

    /// <summary>Başarım listesi ve bir maçta hangilerinin kazanıldığını izleyen sayaç. Kayıt tutmaz; kazanılanı bildirir.</summary>
    public sealed class BasarimTakip
    {
        public const int TankHedefi = 5; public const float AsfaltHedefi = 500f;

        public static readonly BasarimBilgi[] Hepsi =
        {
            new BasarimBilgi { Kod = "ogretici", Ad = "Acemi er", Aciklama = "Öğreticiyi sonuna kadar bitir.", Simge = "ogretici", Grup = "İkmal" },
            new BasarimBilgi { Kod = "tren", Ad = "İlk tren", Aciklama = "Madeni, fabrikayı ve istasyonu rayla bağla.", Simge = "tren", Grup = "İkmal" },
            new BasarimBilgi { Kod = "sanayi", Ad = "Savaş sanayisi", Aciklama = "Aynı savaşta kışla, tank fabrikası ve uçak fabrikası kur.", Simge = "fabrika", Grup = "İkmal" },
            new BasarimBilgi { Kod = "asfalt", Ad = "Yolun efendisi", Aciklama = "Bir savaşta 500 metre asfalt döşe.", Simge = "asfalt", Grup = "İkmal" },
            new BasarimBilgi { Kod = "zafer", Ad = "İlk zafer", Aciklama = "Bir bölümü kazan.", Simge = "cephe", Grup = "Savaş" },
            new BasarimBilgi { Kod = "gok", Ad = "Gökler bizim", Aciklama = "Bir savaşta iki bombardımanı hasarsız püskürt.", Simge = "ucaksavar", Grup = "Savaş" },
            new BasarimBilgi { Kod = "tank", Ad = "Tank avcısı", Aciklama = "Toplam 5 düşman tankı imha et.", Simge = "s_at", Grup = "Savaş", Hedef = TankHedefi },
            new BasarimBilgi { Kod = "soluksuz", Ad = "Soluk almadan", Aciklama = "Bir savaşı hiç durdurmadan kazan.", Simge = "hiz", Grup = "Savaş" },
            new BasarimBilgi { Kod = "meuse", Ad = "Meuse geçilmez", Aciklama = "Sedan'ı ikinci hatta çekilmeden kazan.", Simge = "siper", Grup = "Harekât" },
            new BasarimBilgi { Kod = "kanal", Ad = "Kanalın üstünden", Aciklama = "Manş Kıyısı'nı, rayında en az bir köprü çalışırken kazan.", Simge = "ray", Grup = "Harekât" },
            new BasarimBilgi { Kod = "donusyok", Ad = "Geri dönüş yok", Aciklama = "Kerç'i birlikleri gemilere geri almadan kazan.", Simge = "gemi", Grup = "Harekât" },
            new BasarimBilgi { Kod = "kaplan", Ad = "Ağır zırh", Aciklama = "Normandiya'da Tiger I üret ve o savaşı kazan.", Simge = "tankfab", Grup = "Harekât" },
            new BasarimBilgi { Kod = "baskin", Ad = "Karşı taarruz", Aciklama = "Düşman deposunu ele geçirerek kazan.", Simge = "taarruz", Grup = "Ustalık" },
            new BasarimBilgi { Kod = "dort", Ad = "Dört cephe", Aciklama = "Dört bölümü de kazan.", Simge = "rapor", Grup = "Ustalık", Hedef = 4 },
            new BasarimBilgi { Kod = "zor", Ad = "Demir irade", Aciklama = "Bir bölümü Zor'da kazan.", Simge = "yildiz", Grup = "Ustalık" },
            new BasarimBilgi { Kod = "komutan", Ad = "Başkomutan", Aciklama = "Öbür bütün başarımları kazan.", Simge = "madalya", Grup = "Ustalık" },
        };
        public static BasarimBilgi Bul(string kod) { foreach (var b in Hepsi) if (b.Kod == kod) return b; return null; }

        /// <summary>Kazanılan başarımın kodu. Aynı maçta bir kez bildirilir.</summary>
        public event Action<string> Kazanildi;
        public event Action TankImha;

        readonly Mac m; readonly int bolum; readonly HashSet<string> verilen = new HashSet<string>(); int puskurtulen; bool agirTank, bitti;

        public BasarimTakip(Mac mac, int bolumSirasi)
        {
            m = mac; bolum = bolumSirasi;
            m.TankVuruldu += _ => TankImha?.Invoke();
            m.Uretildi += (t, tur) => { if (t == YapiTuru.TankFabrikasi && tur == (int)TankTuru.Agir) agirTank = true; };
            m.DalgaPuskurtuldu += () => { if (++puskurtulen >= 2) Ver("gok"); };
        }

        void Ver(string kod) { if (verilen.Add(kod)) Kazanildi?.Invoke(kod); }

        /// <summary>Arada bir çağrılır; maç kazanılınca sonuç başarımlarını da dağıtır.</summary>
        public void Denetle()
        {
            if (bitti) return;
            if (m.HatTamam) Ver("tren");
            if (m.Bul(YapiTuru.Kisla) != null && m.Bul(YapiTuru.TankFabrikasi) != null && m.Bul(YapiTuru.UcakFabrikasi) != null) Ver("sanayi");
            float a = 0f; foreach (var y in m.Yollar) if (y.Asfalt) a += y.Uzunluk; if (a >= AsfaltHedefi) Ver("asfalt");
            if (m.Durum == MacDurumu.Kaybedildi) { bitti = true; return; }
            if (m.Durum != MacDurumu.Kazanildi) return;
            bitti = true; Ver("zafer");
            if (m.KalanDurdurma >= m.Ayar.DurdurmaSaniye - 0.01f) Ver("soluksuz");
            if (m.Ayar.Zorluk == Zorluk.Zor) Ver("zor");
            if (m.DepoAlindi) Ver("baskin");
            if (bolum == 0 && !m.IkinciHat) Ver("meuse");
            if (bolum == 1 && m.HatTamam) foreach (var r in m.Raylar) if (r.Kopru && !r.Kopuk) { Ver("kanal"); break; }
            if (bolum == 2 && m.CekilmeHakki) Ver("donusyok");
            if (bolum == 3 && agirTank) Ver("kaplan");
        }
    }
}
