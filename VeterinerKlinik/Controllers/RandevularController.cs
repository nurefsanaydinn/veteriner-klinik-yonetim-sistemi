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
        private readonly RandevuService _service;

        public RandevularController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            RandevuService service)
        {
            _context = context;
            _userManager = userManager;
            _service = service;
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

            if (User.IsInRole("Veteriner"))
                return sorgu.Where(r =>
                    r.Veteriner!.KullaniciId == kullaniciId);

            return sorgu.Where(r =>
                r.EvcilHayvan!.SahipId == kullaniciId);
        }

        private IQueryable<EvcilHayvan> YetkiliHayvanlar()
        {
            var sorgu = _context.EvcilHayvanlar.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var kullaniciId = _userManager.GetUserId(User);
                sorgu = sorgu.Where(h =>
                    h.SahipId == kullaniciId);
            }

            return sorgu;
        }

        private async Task SecenekleriHazirla(Randevu? r = null)
        {
            ViewData["EvcilHayvanId"] = new SelectList(
                await YetkiliHayvanlar().ToListAsync(),
                "Id", "Ad", r?.EvcilHayvanId);

            ViewData["HizmetId"] = new SelectList(
                await _context.Hizmetler.ToListAsync(),
                "Id", "Ad", r?.HizmetId);

            var veterinerler = await _context.Veterinerler
                .Select(v => new
                {
                    v.Id,
                    AdSoyad = v.Ad + " " + v.Soyad
                }).ToListAsync();

            ViewData["VeterinerId"] = new SelectList(
                veterinerler,
                "Id", "AdSoyad", r?.VeterinerId);
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> HizmeteGoreVeterinerler(int hizmetId)
        {
            var veterinerler = await _context.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .Select(v => new
                {
                    id = v.Id,
                    adSoyad = v.Ad + " " + v.Soyad
                })
                .ToListAsync();

            return Json(veterinerler);
        }
        public async Task<IActionResult> Index()
        {
            return View(await YetkiliRandevular()
                .OrderByDescending(r => r.BaslangicTarihi)
                .ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            return View(randevu);
        }

        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> Create()
        {
            await SecenekleriHazirla();
            return View();
        }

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

            if (!await YetkiliHayvanlar().AnyAsync(h =>
                h.Id == randevu.EvcilHayvanId))
            {
                ModelState.AddModelError("EvcilHayvanId",
                    "Geçerli bir evcil hayvan seçiniz.");
            }

            if (ModelState.IsValid)
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var hata = await _service
                    .RandevuKontrolAsync(randevu);

                if (hata == null)
                {
                    randevu.Durum = RandevuDurumu.Bekliyor;

                    _context.Randevular.Add(randevu);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError("", hata);
                await transaction.RollbackAsync();
            }

            await SecenekleriHazirla(randevu);
            return View(randevu);
        }

        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> Edit(int? id)
        {
            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return BadRequest("Sadece bekleyen randevular düzenlenebilir.");

            await SecenekleriHazirla(randevu);
            return View(randevu);
        }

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
                return BadRequest();

            if (!await YetkiliHayvanlar().AnyAsync(h =>
                h.Id == randevu.EvcilHayvanId))
            {
                ModelState.AddModelError("EvcilHayvanId",
                    "Geçerli bir evcil hayvan seçiniz.");
            }

            if (ModelState.IsValid)
            {
                var hata = await _service
                    .RandevuKontrolAsync(randevu);

                if (hata == null)
                {
                    mevcut.EvcilHayvanId = randevu.EvcilHayvanId;
                    mevcut.VeterinerId = randevu.VeterinerId;
                    mevcut.HizmetId = randevu.HizmetId;
                    mevcut.BaslangicTarihi = randevu.BaslangicTarihi;
                    mevcut.BitisTarihi = randevu.BitisTarihi;
                    mevcut.SureDakika = randevu.SureDakika;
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
                return BadRequest();

            if (randevu.BaslangicTarihi <= DateTime.Now)
                return BadRequest("Geçmiş randevu onaylanamaz.");

            randevu.Durum = RandevuDurumu.Onaylandi;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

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
                return BadRequest();

            randevu.Durum = RandevuDurumu.Reddedildi;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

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
                return BadRequest();

            if (randevu.BaslangicTarihi > DateTime.Now)
                return BadRequest("Randevu henüz başlamadı.");

            if (string.IsNullOrWhiteSpace(muayeneNotu) ||
                muayeneNotu.Length > 2000)
                return BadRequest("Geçerli bir muayene notu giriniz.");

            randevu.MuayeneNotu = muayeneNotu;
            randevu.Durum = RandevuDurumu.Tamamlandi;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Üye")]
        public async Task<IActionResult> Delete(int? id)
        {
            var randevu = await YetkiliRandevular()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound();

            return View(randevu);
        }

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
                    return BadRequest();

                if (randevu.BaslangicTarihi <= DateTime.Now)
                    return BadRequest();

                randevu.Durum = RandevuDurumu.IptalEdildi;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}