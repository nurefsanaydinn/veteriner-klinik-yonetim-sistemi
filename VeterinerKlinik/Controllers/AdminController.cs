using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;

        public AdminController(UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Kullanicilar()
        {
            var uyeler = await _userManager.GetUsersInRoleAsync("Üye");
            return View(uyeler);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerYap(string id)
        {
            var kullanici = await _userManager.FindByIdAsync(id);

            if (kullanici == null)
                return NotFound();

            if (await _userManager.IsInRoleAsync(kullanici, "Admin") ||
                !await _userManager.IsInRoleAsync(kullanici, "Üye"))
                return BadRequest();

            var sonuc = await _userManager.AddToRoleAsync(
                kullanici, "Veteriner");

            if (!sonuc.Succeeded)
            {
                TempData["Hata"] = "Veteriner rolü atanamadı.";
                return RedirectToAction(nameof(Kullanicilar));
            }

            var silmeSonucu = await _userManager.RemoveFromRoleAsync(
                kullanici, "Üye");

            if (!silmeSonucu.Succeeded)
            {
                await _userManager.RemoveFromRoleAsync(
                    kullanici, "Veteriner");

                TempData["Hata"] = "Rol değiştirme işlemi tamamlanamadı.";
            }
            else
            {
                TempData["Mesaj"] = "Veteriner rolü başarıyla atandı.";
            }

            return RedirectToAction(nameof(Kullanicilar));
        }
    }
}