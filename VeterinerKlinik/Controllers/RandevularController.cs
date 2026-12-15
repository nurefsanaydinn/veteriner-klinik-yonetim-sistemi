
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin,Veteriner,Üye")]
    public class RandevularController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RandevuService _randevuService;

        public RandevularController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            RandevuService randevuService)
        {
            _context = context;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        private IQueryable<Randevu> YetkiliRandevular()
        {
            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            var kullaniciId = _userManager.GetUserId(User);

            if (User.IsInRole("Admin"))
                return sorgu;

            if (kullaniciId == null)
                return sorgu.Where(r => false);

            if (User.IsInRole("Veteriner"))
            {
                return sorgu.Where(r =>
                    r.Veteriner!.KullaniciId == kullaniciId);
            }

            return sorgu.Where(r =>
                r.EvcilHayvan!.SahipId == kullaniciId);
        }

        private IQueryable<EvcilHayvan> YetkiliHayvanlar()
        {
            var kullaniciId = _userManager.GetUserId(User);

            if (User.IsInRole("Admin"))
                return _context.EvcilHayvanlar;

            return _context.EvcilHayvanlar.Where(h =>
                kullaniciId != null &&
                h.SahipId == kullaniciId);
        }

        private async Task SecenekleriHazirla(
            Randevu? randevu = null)
        {
            ViewData["EvcilHayvanId"] = new SelectList(
                await YetkiliHayvanlar().ToListAsync(),
                "Id", "Ad", randevu?.EvcilHayvanId);

            ViewData["HizmetId"] = new SelectList(
                await _context.Hizmetler.ToListAsync(),
                "Id", "Ad", randevu?.HizmetId);

            var veterinerler = await _context.Veterinerler
                .Select(v => new
                {
                    v.Id,
                    AdSoyad = v.Ad + " " + v.Soyad
                })
                .ToListAsync();

            ViewData["VeterinerId"] = new SelectList(
                veterinerler,
                "Id", "AdSoyad", randevu?.VeterinerId);
        }

        // Hizmete göre veteriner filtreleme

        [HttpGet]
        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> HizmeteGoreVeterinerler(
            int hizmetId)
        {
            var veterinerler = await _context.Veterinerler
                .Where(v => v.Hizmetler.Any(h =>
                    h.Id == hizmetId))
                .Select(v => new
                {
                    id = v.Id,
                    adSoyad = v.Ad + " " + v.Soyad
                })
                .ToListAsync();

            return Json(veterinerler);
        }

        // Randevuları listeleme

        public async Task<IActionResult> Index()
        {
            var randevular = await YetkiliRandevular()
                .OrderByDescending(r => r.BaslangicTarihi)
                .ToListAsync();

            return View(randevular);
        }

        // Randevu detayları

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            return View(randevu);
        }

        // Randevu oluşturma ekranı

        [HttpGet]
        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> Create()
        {
            await SecenekleriHazirla();

            return View();
        }

        // Ortak servis ile randevu oluşturma

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> Create(
            [Bind("EvcilHayvanId,VeterinerId,HizmetId,BaslangicTarihi")]
            Randevu randevu)
        {
            ModelState.Remove("SureDakika");
            ModelState.Remove("Ucret");
            ModelState.Remove("BitisTarihi");

            if (ModelState.IsValid)
            {
                var kullaniciId =
                    _userManager.GetUserId(User);

                if (kullaniciId == null)
                    return Unauthorized();

                var sonuc = await _randevuService
                    .RandevuOlusturAsync(
                        randevu,
                        kullaniciId,
                        User.IsInRole("Admin"));

                if (sonuc.Hata == null)
                    return RedirectToAction(nameof(Index));

                ModelState.AddModelError("", sonuc.Hata);
            }

            await SecenekleriHazirla(randevu);

            return View(randevu);
        }

        // Randevu düzenleme ekranı

        [HttpGet]
        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return BadRequest(
                    "Sadece bekleyen randevular düzenlenebilir.");

            await SecenekleriHazirla(randevu);

            return View(randevu);
        }

        // Randevu güncelleme

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,EvcilHayvanId,VeterinerId,HizmetId,BaslangicTarihi")]
            Randevu randevu)
        {
            if (id != randevu.Id)
                return NotFound();

            ModelState.Remove("SureDakika");
            ModelState.Remove("Ucret");
            ModelState.Remove("BitisTarihi");

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var mevcut = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (mevcut == null)
                return NotFound();

            if (mevcut.Durum != RandevuDurumu.Bekliyor)
                return BadRequest(
                    "Sadece bekleyen randevular düzenlenebilir.");

            if (!await YetkiliHayvanlar().AnyAsync(h =>
                h.Id == randevu.EvcilHayvanId))
            {
                ModelState.AddModelError(
                    "EvcilHayvanId",
                    "Geçerli bir evcil hayvan seçiniz.");
            }

            if (ModelState.IsValid)
            {
                var hata = await _randevuService
                    .RandevuKontrolAsync(randevu);

                if (hata == null)
                {
                    mevcut.EvcilHayvanId =
                        randevu.EvcilHayvanId;

                    mevcut.VeterinerId =
                        randevu.VeterinerId;

                    mevcut.HizmetId =
                        randevu.HizmetId;

                    mevcut.BaslangicTarihi =
                        randevu.BaslangicTarihi;

                    mevcut.BitisTarihi =
                        randevu.BitisTarihi;

                    mevcut.SureDakika =
                        randevu.SureDakika;

                    mevcut.Ucret = randevu.Ucret;

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError("", hata);
            }

            await transaction.RollbackAsync();

            await SecenekleriHazirla(randevu);

            return View(randevu);
        }

        // Randevu onaylama

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Onayla(int id)
        {
            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return BadRequest(
                    "Bu randevu onaylanamaz.");

            if (randevu.BaslangicTarihi <= DateTime.Now)
                return BadRequest(
                    "Geçmiş randevu onaylanamaz.");

            randevu.Durum = RandevuDurumu.Onaylandi;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Randevu reddetme

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reddet(int id)
        {
            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return BadRequest(
                    "Bu randevu reddedilemez.");

            randevu.Durum = RandevuDurumu.Reddedildi;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Muayene notu ve randevu tamamlama

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Tamamla(
            int id, string? muayeneNotu)
        {
            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            if (randevu.Durum != RandevuDurumu.Onaylandi)
                return BadRequest(
                    "Sadece onaylanan randevular tamamlanabilir.");

            if (randevu.BaslangicTarihi > DateTime.Now)
                return BadRequest(
                    "Randevu zamanı henüz gelmedi.");

            if (string.IsNullOrWhiteSpace(muayeneNotu))
                return BadRequest(
                    "Muayene notu boş bırakılamaz.");

            if (muayeneNotu.Length > 2000)
                return BadRequest(
                    "Muayene notu en fazla 2000 karakter olabilir.");

            randevu.MuayeneNotu = muayeneNotu.Trim();
            randevu.Durum = RandevuDurumu.Tamamlandi;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Silme ve iptal ekranı

        [HttpGet]
        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            return View(randevu);
        }

        // Silme ve iptal işlemi

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            if (User.IsInRole("Admin"))
            {
                _context.Randevular.Remove(randevu);
            }
            else
            {
                if (randevu.Durum != RandevuDurumu.Bekliyor &&
                    randevu.Durum != RandevuDurumu.Onaylandi)
                {
                    return BadRequest(
                        "Bu randevu iptal edilemez.");
                }

                if (randevu.BaslangicTarihi <= DateTime.Now)
                    return BadRequest(
                        "Geçmiş randevu iptal edilemez.");

                randevu.Durum = RandevuDurumu.IptalEdildi;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
