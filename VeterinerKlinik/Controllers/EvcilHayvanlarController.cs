using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin,Üye")]
    public class EvcilHayvanlarController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public EvcilHayvanlarController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private IQueryable<EvcilHayvan> YetkiliHayvanlar()
        {
            var sorgu = _context.EvcilHayvanlar
                .Include(e => e.Sahip).AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var kullaniciId = _userManager.GetUserId(User);
                sorgu = sorgu.Where(e => e.SahipId == kullaniciId);
            }

            return sorgu;
        }

        private async Task SahipleriHazirla(string? sahipId = null)
        {
            var uyeler = await _userManager.GetUsersInRoleAsync("Üye");

            ViewData["SahipId"] = new SelectList(
                uyeler, "Id", "Email", sahipId);
        }

        private void HayvanKontrol(EvcilHayvan hayvan)
        {
            if (hayvan.DogumTarihi.Date > DateTime.Today)
            {
                ModelState.AddModelError("DogumTarihi",
                    "Doğum tarihi gelecekte olamaz.");
            }
        }

        public async Task<IActionResult> Index()
        {
            return View(await YetkiliHayvanlar().ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            var hayvan = await YetkiliHayvanlar()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
                return NotFound();

            return View(hayvan);
        }

        public async Task<IActionResult> Create()
        {
            await SahipleriHazirla();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")]
            EvcilHayvan hayvan)
        {
            if (!User.IsInRole("Admin"))
            {
                hayvan.SahipId = _userManager.GetUserId(User)!;
                ModelState.Remove("SahipId");
            }
            else
            {
                var sahip = await _userManager.FindByIdAsync(
                    hayvan.SahipId ?? "");

                if (sahip == null ||
                    !await _userManager.IsInRoleAsync(sahip, "Üye"))
                {
                    ModelState.AddModelError("SahipId",
                        "Geçerli bir hayvan sahibi seçiniz.");
                }
            }

            HayvanKontrol(hayvan);

            if (ModelState.IsValid)
            {
                _context.EvcilHayvanlar.Add(hayvan);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await SahipleriHazirla(hayvan.SahipId);
            return View(hayvan);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            var hayvan = await YetkiliHayvanlar()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
                return NotFound();

            await SahipleriHazirla(hayvan.SahipId);
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")]
            EvcilHayvan hayvan)
        {
            if (id != hayvan.Id)
                return NotFound();

            var mevcut = await YetkiliHayvanlar()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (mevcut == null)
                return NotFound();

            hayvan.SahipId = mevcut.SahipId;
            ModelState.Remove("SahipId");

            HayvanKontrol(hayvan);

            if (ModelState.IsValid)
            {
                mevcut.Ad = hayvan.Ad;
                mevcut.Tur = hayvan.Tur;
                mevcut.Irk = hayvan.Irk;
                mevcut.DogumTarihi = hayvan.DogumTarihi;
                mevcut.Kilo = hayvan.Kilo;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await SahipleriHazirla(mevcut.SahipId);
            return View(hayvan);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            var hayvan = await YetkiliHayvanlar()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
                return NotFound();

            return View(hayvan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await YetkiliHayvanlar()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
                return NotFound();

            if (await _context.Randevular
                .AnyAsync(r => r.EvcilHayvanId == id) ||
                await _context.AsiKayitlari
                .AnyAsync(a => a.EvcilHayvanId == id))
            {
                ModelState.AddModelError("",
                    "Randevusu veya aşı kaydı bulunan hayvan silinemez.");

                return View("Delete", hayvan);
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}