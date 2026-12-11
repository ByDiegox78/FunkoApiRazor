using FunkoApiV._2.Models;
using FunkoApiV._2.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FunkoApiRazor.Pages.Account;
[AllowAnonymous]
public class Register(SignInManager<AppUser> sign, UserManager<AppUser> manager) : PageModel {
    [BindProperty]
    public RegisterInput Input { get; set; }
    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync() {
        if (!ModelState.IsValid) {
            return Page();
        }

        var user = new AppUser {
            UserName = Input.Email,
            Email = Input.Email,
            EmailConfirmed = true
        };
        var res = await manager.CreateAsync(user, Input.Password);

        if (!res.Succeeded) {
            foreach (var i in res.Errors) {
                ModelState.AddModelError(string.Empty, i.Description);
            }
            return Page();
        }
        await manager.AddToRoleAsync(user, "USER");
        await sign.SignInAsync(user, isPersistent:false);
        TempData["Exito"] = $"Cuenta: {Input.Email} creada";
        return RedirectToPage("/Funkos/IndexModel");
        
    }
}