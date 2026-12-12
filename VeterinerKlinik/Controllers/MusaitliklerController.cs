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
    public class MusaitliklerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MusaitliklerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Musaitlikler
        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.Musaitlikler.Include(m => m.Veteriner);
            return View(await applicationDbContext.ToListAsync());
        }

        // GET: Musaitlikler/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var musaitlik = await _context.Musaitlikler
                .Include(m => m.Veteriner)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (musaitlik == null)
            {
                return NotFound();
            }

            return View(musaitlik);
        }

        // GET: Musaitlikler/Create
        public IActionResult Create()
        {
            ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "Ad");
            return View();
        }

        // POST: Musaitlikler/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] Musaitlik musaitlik)
        {
            if (musaitlik.BaslangicSaati >= musaitlik.BitisSaati)
            {
                ModelState.AddModelError("BitisSaati",
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            if (await _context.Musaitlikler.AnyAsync(m =>
                m.VeterinerId == musaitlik.VeterinerId &&
                m.Gun == musaitlik.Gun &&
                m.Id != musaitlik.Id &&
                m.BaslangicSaati < musaitlik.BitisSaati &&
                m.BitisSaati > musaitlik.BaslangicSaati))
            {
                ModelState.AddModelError("BaslangicSaati",
                    "Veterinerin bu saatlerde başka bir müsaitlik kaydı bulunmaktadır.");
            }
            if (ModelState.IsValid)
            {
                _context.Add(musaitlik);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "Ad", musaitlik.VeterinerId);
            return View(musaitlik);
        }

        // GET: Musaitlikler/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var musaitlik = await _context.Musaitlikler.FindAsync(id);
            if (musaitlik == null)
            {
                return NotFound();
            }
            ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "Ad", musaitlik.VeterinerId);
            return View(musaitlik);
        }

        // POST: Musaitlikler/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] Musaitlik musaitlik)
        {
            if (id != musaitlik.Id)
            {
                return NotFound();
            }
            if (musaitlik.BaslangicSaati >= musaitlik.BitisSaati)
            {
                ModelState.AddModelError("BitisSaati",
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            if (await _context.Musaitlikler.AnyAsync(m =>
                m.VeterinerId == musaitlik.VeterinerId &&
                m.Gun == musaitlik.Gun &&
                m.Id != musaitlik.Id &&
                m.BaslangicSaati < musaitlik.BitisSaati &&
                m.BitisSaati > musaitlik.BaslangicSaati))
            {
                ModelState.AddModelError("BaslangicSaati",
                    "Veterinerin bu saatlerde başka bir müsaitlik kaydı bulunmaktadır.");
            }
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(musaitlik);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MusaitlikExists(musaitlik.Id))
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
            ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "Ad", musaitlik.VeterinerId);
            return View(musaitlik);
        }

        // GET: Musaitlikler/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var musaitlik = await _context.Musaitlikler
                .Include(m => m.Veteriner)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (musaitlik == null)
            {
                return NotFound();
            }

            return View(musaitlik);
        }

        // POST: Musaitlikler/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var musaitlik = await _context.Musaitlikler.FindAsync(id);
            if (musaitlik != null)
            {
                _context.Musaitlikler.Remove(musaitlik);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MusaitlikExists(int id)
        {
            return _context.Musaitlikler.Any(e => e.Id == id);
        }
    }
}
