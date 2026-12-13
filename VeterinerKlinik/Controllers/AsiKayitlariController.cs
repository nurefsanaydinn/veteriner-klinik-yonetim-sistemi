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
    public class AsiKayitlariController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AsiKayitlariController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private IQueryable<EvcilHayvan> YetkiliHayvanlar()
        {
            var sorgu = _context.EvcilHayvanlar.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var kullaniciId = _userManager.GetUserId(User);
                sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
            }

            return sorgu;
        }

        private IQueryable<AsiKaydi> YetkiliAsilar()
        {
            return _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => YetkiliHayvanlar()
                    .Any(h => h.Id == a.EvcilHayvanId));
        }

        private async Task HayvanlariHazirla(int? secilenId = null)
        {
            ViewData["EvcilHayvanId"] = new SelectList(
                await YetkiliHayvanlar().ToListAsync(),
                "Id", "Ad", secilenId);
        }

        private async Task AsiKontrol(AsiKaydi asi)
        {
            if (!await YetkiliHayvanlar()
                .AnyAsync(h => h.Id == asi.EvcilHayvanId))
            {
                ModelState.AddModelError("EvcilHayvanId",
                    "Geçerli bir evcil hayvan seçiniz.");
            }

            if (asi.YapilmaTarihi.Date > DateTime.Today)
            {
                ModelState.AddModelError("YapilmaTarihi",
                    "Aşı yapılma tarihi gelecekte olamaz.");
            }

            if (asi.SonrakiDozTarihi.Date <= asi.YapilmaTarihi.Date)
            {
                ModelState.AddModelError("SonrakiDozTarihi",
                    "Sonraki doz tarihi aşı tarihinden sonra olmalıdır.");
            }
        }

        public async Task<IActionResult> Index()
        {
            return View(await YetkiliAsilar().ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            var asi = await YetkiliAsilar()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
                return NotFound();

            return View(asi);
        }

        public async Task<IActionResult> Create()
        {
            await HayvanlariHazirla();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Aciklama")]
            AsiKaydi asi)
        {
            await AsiKontrol(asi);

            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(asi);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await HayvanlariHazirla(asi.EvcilHayvanId);
            return View(asi);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            var asi = await YetkiliAsilar()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
                return NotFound();

            await HayvanlariHazirla(asi.EvcilHayvanId);
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Aciklama")]
            AsiKaydi asi)
        {
            if (id != asi.Id)
                return NotFound();

            var mevcut = await YetkiliAsilar()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (mevcut == null)
                return NotFound();

            await AsiKontrol(asi);

            if (ModelState.IsValid)
            {
                mevcut.EvcilHayvanId = asi.EvcilHayvanId;
                mevcut.AsiAdi = asi.AsiAdi;
                mevcut.YapilmaTarihi = asi.YapilmaTarihi;
                mevcut.SonrakiDozTarihi = asi.SonrakiDozTarihi;
                mevcut.Aciklama = asi.Aciklama;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await HayvanlariHazirla(asi.EvcilHayvanId);
            return View(asi);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            var asi = await YetkiliAsilar()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
                return NotFound();

            return View(asi);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var asi = await YetkiliAsilar()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
                return NotFound();

            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}