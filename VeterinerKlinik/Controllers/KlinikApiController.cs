using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Services;
using VeterinerKlinik.Data;
using VeterinerKlinik.DTOs;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [ApiController]
    [Route("api/klinik")]
    public class KlinikApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public KlinikApiController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        [HttpPost("randevular")]
        [Authorize(Roles = "Admin,Üye")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuOlustur(
    [FromBody] RandevuOlusturDto dto,
    [FromServices] RandevuService randevuService)
        {
            var kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Unauthorized();

            var randevu = new Randevu
            {
                EvcilHayvanId = dto.EvcilHayvanId,
                VeterinerId = dto.VeterinerId,
                HizmetId = dto.HizmetId,
                BaslangicTarihi = dto.BaslangicTarihi
            };

            var sonuc = await randevuService.RandevuOlusturAsync(
                randevu,
                kullaniciId,
                User.IsInRole("Admin"));

            if (sonuc.Hata != null)
                return BadRequest(new { mesaj = sonuc.Hata });

            var kayit = sonuc.Randevu!;

            return StatusCode(201, new
            {
                id = kayit.Id,
                baslangicTarihi = kayit.BaslangicTarihi,
                bitisTarihi = kayit.BitisTarihi,
                sureDakika = kayit.SureDakika,
                ucret = kayit.Ucret,
                durum = kayit.Durum.ToString()
            });
        }
        [HttpGet("hizmetler")]
        public async Task<IActionResult> Hizmetler(
            decimal? maksimumUcret)
        {
            if (maksimumUcret.HasValue && maksimumUcret.Value < 0)
                return BadRequest("Ücret negatif olamaz.");

            var sorgu = _context.Hizmetler.AsQueryable();

            if (maksimumUcret.HasValue)
            {
                sorgu = sorgu.Where(h =>
                    h.Ucret <= maksimumUcret.Value);
            }

            var sonuc = await sorgu
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToListAsync();

            return Ok(sonuc);
        }

        [HttpGet("hizmetler/{id:int}")]
        public async Task<IActionResult> HizmetDetay(int id)
        {
            var hizmet = await _context.Hizmetler
                .Where(h => h.Id == id)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .FirstOrDefaultAsync();

            if (hizmet == null)
                return NotFound("Hizmet bulunamadı.");

            return Ok(hizmet);
        }

        [HttpGet("veterinerler")]
        public async Task<IActionResult> Veterinerler(
            int? hizmetId)
        {
            var sorgu = _context.Veterinerler.AsQueryable();

            if (hizmetId.HasValue)
            {
                sorgu = sorgu.Where(v =>
                    v.Hizmetler.Any(h =>
                        h.Id == hizmetId.Value));
            }

            var sonuc = await sorgu
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.Ad + " " + v.Soyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Hizmetler = v.Hizmetler
                        .Select(h => h.Ad)
                        .ToList()
                })
                .ToListAsync();

            return Ok(sonuc);
        }

        [HttpGet("randevular")]
        [Authorize(Roles = "Admin,Veteriner,Üye")]
        public async Task<IActionResult> Randevular(
            RandevuDurumu? durum)
        {
            var sorgu = _context.Randevular.AsQueryable();

            var kullaniciId = _userManager.GetUserId(User);

            if (!User.IsInRole("Admin"))
            {
                if (User.IsInRole("Veteriner"))
                {
                    sorgu = sorgu.Where(r =>
                        r.Veteriner!.KullaniciId == kullaniciId);
                }
                else
                {
                    sorgu = sorgu.Where(r =>
                        r.EvcilHayvan!.SahipId == kullaniciId);
                }
            }

            if (durum.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.Durum == durum.Value);
            }

            var sonuc = await sorgu
                .OrderByDescending(r => r.BaslangicTarihi)
                .Select(r => new RandevuDto
                {
                    Id = r.Id,
                    EvcilHayvan = r.EvcilHayvan!.Ad,
                    Veteriner = r.Veteriner!.Ad + " "
                        + r.Veteriner.Soyad,
                    Hizmet = r.Hizmet!.Ad,
                    BaslangicTarihi = r.BaslangicTarihi,
                    BitisTarihi = r.BitisTarihi,
                    SureDakika = r.SureDakika,
                    Ucret = r.Ucret,
                    Durum = r.Durum.ToString(),
                    MuayeneNotu = r.MuayeneNotu
                })
                .ToListAsync();

            return Ok(sonuc);
        }
    }
}