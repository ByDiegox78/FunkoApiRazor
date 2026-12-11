using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FunkoApiRazor.Pages.Account;
[AllowAnonymous]
public class AccessDenied : PageModel {
    public void OnGet() {
        
    }
}