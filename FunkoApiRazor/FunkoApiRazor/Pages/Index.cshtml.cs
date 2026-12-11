using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FunkoApiRazor.Pages;

public class IndexModel : PageModel {
    public IActionResult OnGet() {
        return RedirectToPage("/Funkos/IndexModel");
    }
}