using FunkoApiV._2.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FunkoApiRazor.Pages.Account;

public class SignOut(SignInManager<AppUser> sign) : PageModel {
    public async Task<IActionResult> OnPostAsync() {
        await sign.SignOutAsync();
        //HttpContext.Session.Clear();
        return RedirectToPage("/Account/Login");
    }
}