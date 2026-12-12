using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class KlinikCalismaSaatleriController : Controller
    {
        private readonly ApplicationDbContext _context;

        public KlinikCalismaSaatleriController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: KlinikCalismaSaatleri
        public async Task<IActionResult> Index()
        {
            return View(await _context.KlinikCalismaSaatleri.ToListAsync());
        }

        // GET: KlinikCalismaSaatleri/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var klinikCalismaSaati = await _context.KlinikCalismaSaatleri
                .FirstOrDefaultAsync(m => m.Id == id);
            if (klinikCalismaSaati == null)
            {
                return NotFound();
            }

            return View(klinikCalismaSaati);
        }

        // GET: KlinikCalismaSaatleri/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: KlinikCalismaSaatleri/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Gun,AcilisSaati,KapanisSaati,AcikMi")] KlinikCalismaSaati klinikCalismaSaati)
        {
            if (klinikCalismaSaati.AcikMi &&
    klinikCalismaSaati.AcilisSaati >= klinikCalismaSaati.KapanisSaati)
            {
                ModelState.AddModelError("KapanisSaati",
                    "Kapanış saati açılış saatinden sonra olmalıdır.");
            }

            if (await _context.KlinikCalismaSaatleri.AnyAsync(k =>
                k.Gun == klinikCalismaSaati.Gun &&
                k.Id != klinikCalismaSaati.Id))
            {
                ModelState.AddModelError("Gun",
                    "Bu gün için zaten çalışma saati tanımlanmıştır.");
            }
            if (ModelState.IsValid)
            {
                _context.Add(klinikCalismaSaati);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(klinikCalismaSaati);
        }

        // GET: KlinikCalismaSaatleri/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var klinikCalismaSaati = await _context.KlinikCalismaSaatleri.FindAsync(id);
            if (klinikCalismaSaati == null)
            {
                return NotFound();
            }
            return View(klinikCalismaSaati);
        }

        // POST: KlinikCalismaSaatleri/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Gun,AcilisSaati,KapanisSaati,AcikMi")] KlinikCalismaSaati klinikCalismaSaati)
        {
            if (id != klinikCalismaSaati.Id)
            {
                return NotFound();
            }
            if (klinikCalismaSaati.AcikMi &&
    klinikCalismaSaati.AcilisSaati >= klinikCalismaSaati.KapanisSaati)
            {
                ModelState.AddModelError("KapanisSaati",
                    "Kapanış saati açılış saatinden sonra olmalıdır.");
            }

            if (await _context.KlinikCalismaSaatleri.AnyAsync(k =>
                k.Gun == klinikCalismaSaati.Gun &&
                k.Id != klinikCalismaSaati.Id))
            {
                ModelState.AddModelError("Gun",
                    "Bu gün için zaten çalışma saati tanımlanmıştır.");
            }
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(klinikCalismaSaati);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!KlinikCalismaSaatiExists(klinikCalismaSaati.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(klinikCalismaSaati);
        }

        // GET: KlinikCalismaSaatleri/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var klinikCalismaSaati = await _context.KlinikCalismaSaatleri
                .FirstOrDefaultAsync(m => m.Id == id);
            if (klinikCalismaSaati == null)
            {
                return NotFound();
            }

            return View(klinikCalismaSaati);
        }

        // POST: KlinikCalismaSaatleri/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var klinikCalismaSaati = await _context.KlinikCalismaSaatleri.FindAsync(id);
            if (klinikCalismaSaati != null)
            {
                _context.KlinikCalismaSaatleri.Remove(klinikCalismaSaati);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool KlinikCalismaSaatiExists(int id)
        {
            return _context.KlinikCalismaSaatleri.Any(e => e.Id == id);
        }
    }
}
