using FunkoApiV._2.Models;
using FunkoApiV._2.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FunkoApiRazor.Pages.Account;
[Authorize]
public class MiCuenta(UserManager<AppUser> user, SignInManager<AppUser> sign) : PageModel {
    [BindProperty] public ChangePassword Input { get; set; } = new();
    public async Task<IActionResult> OnGet() {
        var usuario = await user.GetUserAsync(User);
        if (usuario is null) {
            return RedirectToPage("/Account/Login");
        }
        return Page();
    }

    public async Task<IActionResult> OnPost() {
        if (!ModelState.IsValid) return Page();

        var usuario = await user.GetUserAsync(User);
        if (usuario is null) return RedirectToPage("/Account/Login");

        var res = await user.ChangePasswordAsync(usuario, Input.OldPassword, Input.NewPassword);
        if (!res.Succeeded) {
            foreach (var e in res.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return Page();
        }
        await sign.RefreshSignInAsync(usuario);
        TempData["Exito"] = "Contraseña actualizada correctamente.";
        return RedirectToPage();
    }
}