using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using System.Data;

namespace VeterinerKlinik.Services
{
    public class RandevuService
    {
        private readonly ApplicationDbContext _context;

        public RandevuService(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<(Randevu? Randevu, string? Hata)>
    RandevuOlusturAsync(
        Randevu randevu,
        string kullaniciId,
        bool adminMi)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h =>
                    h.Id == randevu.EvcilHayvanId);

            if (hayvan == null)
                return (null, "Evcil hayvan bulunamadı.");

            if (!adminMi && hayvan.SahipId != kullaniciId)
                return (null, "Bu hayvan için randevu oluşturamazsınız.");

            var hata = await RandevuKontrolAsync(randevu);

            if (hata != null)
                return (null, hata);

            randevu.Id = 0;
            randevu.Durum = RandevuDurumu.Bekliyor;
            randevu.MuayeneNotu = null;

            _context.Randevular.Add(randevu);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (randevu, null);
        }
        public async Task<string?> RandevuKontrolAsync(
            Randevu randevu)
        {
            var hizmet = await _context.Hizmetler
                .FindAsync(randevu.HizmetId);

            if (hizmet == null)
                return "Geçerli bir hizmet seçiniz.";

            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v =>
                    v.Id == randevu.VeterinerId);

            if (veteriner == null)
                return "Geçerli bir veteriner seçiniz.";

            if (!veteriner.Hizmetler.Any(h =>
                h.Id == randevu.HizmetId))
                return "Veteriner bu hizmeti vermemektedir.";

            if (!await _context.EvcilHayvanlar.AnyAsync(h =>
                h.Id == randevu.EvcilHayvanId))
                return "Geçerli bir evcil hayvan seçiniz.";

            if (randevu.BaslangicTarihi <= DateTime.Now)
                return "Geçmiş tarihe randevu alınamaz.";

            randevu.SureDakika = hizmet.SureDakika;
            randevu.Ucret = hizmet.Ucret;

            randevu.BitisTarihi = randevu.BaslangicTarihi
                .AddMinutes(hizmet.SureDakika);

            if (randevu.BaslangicTarihi.Date !=
                randevu.BitisTarihi.Date)
                return "Randevu aynı gün içerisinde bitmelidir.";

            var gun = randevu.BaslangicTarihi.DayOfWeek;

            var baslangic = TimeOnly.FromDateTime(
                randevu.BaslangicTarihi);

            var bitis = TimeOnly.FromDateTime(
                randevu.BitisTarihi);

            var klinikAcik = await _context.KlinikCalismaSaatleri
                .AnyAsync(k =>
                    k.Gun == gun &&
                    k.AcikMi &&
                    k.AcilisSaati <= baslangic &&
                    k.KapanisSaati >= bitis);

            if (!klinikAcik)
                return "Klinik seçilen saatlerde kapalıdır.";

            var musait = await _context.Musaitlikler
                .AnyAsync(m =>
                    m.VeterinerId == randevu.VeterinerId &&
                    m.Gun == gun &&
                    m.BaslangicSaati <= baslangic &&
                    m.BitisSaati >= bitis);

            if (!musait)
                return "Veteriner seçilen saatlerde müsait değildir.";

            var cakisma = await _context.Randevular
                .AnyAsync(r =>
                    r.Id != randevu.Id &&
                    r.VeterinerId == randevu.VeterinerId &&
                    r.Durum != RandevuDurumu.Reddedildi &&
                    r.Durum != RandevuDurumu.IptalEdildi &&
                    r.BaslangicTarihi < randevu.BitisTarihi &&
                    r.BitisTarihi > randevu.BaslangicTarihi);

            if (cakisma)
                return "Seçilen saatlerde başka bir randevu bulunmaktadır.";

            return null;
        }
    }
}