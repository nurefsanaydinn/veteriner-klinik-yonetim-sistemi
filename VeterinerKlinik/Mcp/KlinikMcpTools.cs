using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp
{
    [McpServerToolType]
    public class KlinikMcpTools
    {
        [McpServerTool(Name = "uygun_saatler")]
        [Description("Seçilen hizmet ve tarih için uygun randevu saatlerini listeler.")]
        public static async Task<string> UygunSaatler(
    [Description("Hizmet ID numarası")]
    int hizmetId,
    [Description("Tarih, yyyy-MM-dd formatında")]
    string tarih,
    ApplicationDbContext context,
    IHttpContextAccessor httpContextAccessor)
        {
            var user = httpContextAccessor.HttpContext?.User;

            if (user?.Identity?.IsAuthenticated != true)
                return "Giriş yapmanız gerekiyor.";

            if (!user.IsInRole("Admin") &&
                !user.IsInRole("Üye"))
                return "Bu işlem için yetkiniz yok.";

            if (!DateTime.TryParseExact(
                tarih,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var gun))
                return "Geçersiz tarih formatı.";

            if (gun.Date < DateTime.Today)
                return "Geçmiş tarih seçilemez.";

            var hizmet = await context.Hizmetler
                .FindAsync(hizmetId);

            if (hizmet == null)
                return "Hizmet bulunamadı.";

            var klinik = await context.KlinikCalismaSaatleri
                .FirstOrDefaultAsync(k =>
                    k.Gun == gun.DayOfWeek && k.AcikMi);

            if (klinik == null)
                return "Klinik bu tarihte kapalıdır.";

            var veterinerler = await context.Veterinerler
                .Where(v => v.Hizmetler.Any(h =>
                    h.Id == hizmetId))
                .ToListAsync();

            var uygunSaatler = new List<object>();

            foreach (var veteriner in veterinerler)
            {
                var musaitlikler = await context.Musaitlikler
                    .Where(m =>
                        m.VeterinerId == veteriner.Id &&
                        m.Gun == gun.DayOfWeek)
                    .ToListAsync();

                var randevular = await context.Randevular
                    .Where(r =>
                        r.VeterinerId == veteriner.Id &&
                        r.BaslangicTarihi < gun.AddDays(1) &&
                        r.BitisTarihi > gun &&
                        r.Durum != RandevuDurumu.Reddedildi &&
                        r.Durum != RandevuDurumu.IptalEdildi)
                    .ToListAsync();

                var saat = gun.Add(
                    klinik.AcilisSaati.ToTimeSpan());

                var kapanis = gun.Add(
                    klinik.KapanisSaati.ToTimeSpan());

                while (saat.AddMinutes(hizmet.SureDakika)
                    <= kapanis)
                {
                    var bitis = saat.AddMinutes(
                        hizmet.SureDakika);

                    var musait = musaitlikler.Any(m =>
                        m.BaslangicSaati <=
                            TimeOnly.FromDateTime(saat) &&
                        m.BitisSaati >=
                            TimeOnly.FromDateTime(bitis));

                    var cakisma = randevular.Any(r =>
                        r.BaslangicTarihi < bitis &&
                        r.BitisTarihi > saat);

                    if (musait && !cakisma &&
                        saat > DateTime.Now)
                    {
                        uygunSaatler.Add(new
                        {
                            VeterinerId = veteriner.Id,
                            Veteriner = veteriner.Ad + " "
                                + veteriner.Soyad,
                            Baslangic = saat,
                            Bitis = bitis,
                            Ucret = hizmet.Ucret
                        });
                    }

                    saat = saat.AddMinutes(15);
                }
            }

            if (uygunSaatler.Count == 0)
                return "Uygun randevu saati bulunamadı.";

            return JsonSerializer.Serialize(uygunSaatler);
        }
        [McpServerTool(Name = "randevu_olustur")]
        [Description("Yetkili kullanıcı için yeni randevu oluşturur.")]
        public static async Task<string> RandevuOlustur(
    [Description("Evcil hayvan ID numarası")]
    int evcilHayvanId,
    [Description("Veteriner ID numarası")]
    int veterinerId,
    [Description("Hizmet ID numarası")]
    int hizmetId,
    [Description("Randevu tarihi ve saati, yyyy-MM-dd HH:mm formatında")]
    string baslangicTarihi,
    RandevuService randevuService,
    IHttpContextAccessor httpContextAccessor)
        {
            var user = httpContextAccessor.HttpContext?.User;

            if (user?.Identity?.IsAuthenticated != true)
                return "Giriş yapmanız gerekiyor.";

            if (!user.IsInRole("Admin") &&
                !user.IsInRole("Üye"))
                return "Bu işlem için yetkiniz yok.";

            var kullaniciId = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (kullaniciId == null)
                return "Kullanıcı bulunamadı.";

            if (!DateTime.TryParseExact(
                baslangicTarihi,
                "yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var tarih))
            {
                return "Geçersiz tarih veya saat formatı.";
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                BaslangicTarihi = tarih
            };

            var sonuc = await randevuService
                .RandevuOlusturAsync(
                    randevu,
                    kullaniciId,
                    user.IsInRole("Admin"));

            if (sonuc.Hata != null)
                return sonuc.Hata;

            var kayit = sonuc.Randevu!;

            return JsonSerializer.Serialize(new
            {
                Mesaj = "Randevu başarıyla oluşturuldu.",
                kayit.Id,
                kayit.BaslangicTarihi,
                kayit.BitisTarihi,
                kayit.SureDakika,
                kayit.Ucret,
                Durum = kayit.Durum.ToString()
            });
        }
        [McpServerTool(Name = "asi_takvimi")]
        [Description("Evcil hayvanın aşı takvimini getirir.")]
        public static async Task<string> AsiTakvimi(
            [Description("Evcil hayvanın adı")]
            string hayvanAdi,
            ApplicationDbContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            var user = httpContextAccessor.HttpContext?.User;

            if (user?.Identity?.IsAuthenticated != true)
                return "Giriş yapmanız gerekiyor.";

            if (!user.IsInRole("Admin") &&
                !user.IsInRole("Üye"))
                return "Bu işlem için yetkiniz yok.";

            var kullaniciId = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (kullaniciId == null)
                return "Kullanıcı bulunamadı.";

            var sorgu = context.AsiKayitlari
                .Where(a => a.EvcilHayvan!.Ad == hayvanAdi);

            if (!user.IsInRole("Admin"))
            {
                sorgu = sorgu.Where(a =>
                    a.EvcilHayvan!.SahipId == kullaniciId);
            }

            var asilar = await sorgu
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new
                {
                    Hayvan = a.EvcilHayvan!.Ad,
                    a.AsiAdi,
                    a.YapilmaTarihi,
                    a.SonrakiDozTarihi,
                    a.Aciklama
                })
                .ToListAsync();

            if (asilar.Count == 0)
                return "Aşı kaydı bulunamadı.";

            return JsonSerializer.Serialize(asilar);
        }
    }
}