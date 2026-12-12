using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerlerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public VeterinerlerController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task SecenekleriHazirla(
            string? kullaniciId = null,
            int[]? secilenHizmetler = null)
        {
            var kullanicilar = await _userManager
                .GetUsersInRoleAsync("Veteriner");

            ViewData["KullaniciId"] = new SelectList(
                kullanicilar, "Id", "Email", kullaniciId);

            ViewData["Hizmetler"] = new MultiSelectList(
                await _context.Hizmetler.ToListAsync(),
                "Id", "Ad", secilenHizmetler);
        }

        private async Task KullaniciKontrol(
            string? kullaniciId, int veterinerId)
        {
            if (string.IsNullOrEmpty(kullaniciId))
                return;

            var kullanici = await _userManager
                .FindByIdAsync(kullaniciId);

            if (kullanici == null ||
                !await _userManager.IsInRoleAsync(
                    kullanici, "Veteriner"))
            {
                ModelState.AddModelError("KullaniciId",
                    "Geçerli bir veteriner hesabı seçiniz.");
            }

            if (await _context.Veterinerler.AnyAsync(v =>
                v.KullaniciId == kullaniciId &&
                v.Id != veterinerId))
            {
                ModelState.AddModelError("KullaniciId",
                    "Bu hesap başka bir veterinere bağlıdır.");
            }
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.Hizmetler)
                .ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return NotFound();

            return View(veteriner);
        }

        public async Task<IActionResult> Create()
        {
            await SecenekleriHazirla();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Ad,Soyad,UzmanlikAlani,Telefon,Email,KullaniciId")]
            Veteriner veteriner,
            int[] secilenHizmetler)
        {
            await KullaniciKontrol(veteriner.KullaniciId, 0);

            var hizmetler = await _context.Hizmetler
                .Where(h => secilenHizmetler.Contains(h.Id))
                .ToListAsync();

            if (hizmetler.Count == 0)
                ModelState.AddModelError("",
                    "En az bir hizmet seçiniz.");

            if (ModelState.IsValid)
            {
                veteriner.Hizmetler = hizmetler;

                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await SecenekleriHazirla(
                veteriner.KullaniciId, secilenHizmetler);

            return View(veteriner);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return NotFound();

            await SecenekleriHazirla(
                veteriner.KullaniciId,
                veteriner.Hizmetler.Select(h => h.Id).ToArray());

            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Ad,Soyad,UzmanlikAlani,Telefon,Email,KullaniciId")]
            Veteriner veteriner,
            int[] secilenHizmetler)
        {
            if (id != veteriner.Id)
                return NotFound();

            var mevcut = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (mevcut == null)
                return NotFound();

            await KullaniciKontrol(veteriner.KullaniciId, id);

            var hizmetler = await _context.Hizmetler
                .Where(h => secilenHizmetler.Contains(h.Id))
                .ToListAsync();

            if (hizmetler.Count == 0)
                ModelState.AddModelError("",
                    "En az bir hizmet seçiniz.");

            if (ModelState.IsValid)
            {
                mevcut.Ad = veteriner.Ad;
                mevcut.Soyad = veteriner.Soyad;
                mevcut.UzmanlikAlani = veteriner.UzmanlikAlani;
                mevcut.Telefon = veteriner.Telefon;
                mevcut.Email = veteriner.Email;
                mevcut.KullaniciId = veteriner.KullaniciId;

                mevcut.Hizmetler.Clear();

                foreach (var hizmet in hizmetler)
                    mevcut.Hizmetler.Add(hizmet);

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await SecenekleriHazirla(
                veteriner.KullaniciId, secilenHizmetler);

            return View(veteriner);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return NotFound();

            return View(veteriner);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return NotFound();

            if (await _context.Randevular
                .AnyAsync(r => r.VeterinerId == id))
            {
                ModelState.AddModelError("",
                    "Randevusu bulunan veteriner silinemez.");

                return View("Delete", veteriner);
            }

            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}