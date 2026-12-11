using FunkoApiV._2.Models;
using FunkoApiV._2.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FunkoApiRazor.Pages.Account;
[AllowAnonymous]
public class Login(SignInManager<AppUser> sign) : PageModel {
    [BindProperty]
    public LoginInput Input { get; set; } = new();
    
    public void OnGet(string? returnUrl = null) =>
        Input.ReturnUrl = returnUrl;

    

    public async Task<IActionResult> OnPostAsync() {
        if (!ModelState.IsValid) return Page();
        
        var res = await sign.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, true);
        if (res.Succeeded) {
            return Url.IsLocalUrl(Input.ReturnUrl) ? Redirect(Input.ReturnUrl!) : RedirectToPage("/Funkos/IndexModel");
        }
        ModelState.AddModelError(string.Empty, res.IsLockedOut ? "La cuenta está bloqueada por intentarlo varias veces" : "Correo/Clave Incorrecto");
        return Page();
    }
    
}