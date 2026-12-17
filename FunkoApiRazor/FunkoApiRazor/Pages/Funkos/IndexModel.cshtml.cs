using FunkoApiV._2.Dto;
using FunkoApiV._2.Dto.Common;
using FunkoApiV._2.Dto.Proveedor;
using FunkoApiV._2.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace FunkoApiRazor.Pages.Funkos;
[OutputCache(PolicyName = "funkos")]
public class IndexModel(
    IFunkoService service, 
    ICategoriaService serviceCategoria, 
    IProveedorService proveedorService, 
    IOutputCacheStore cacheSalida,
    IAuthorizationService auth) : PageModel {
    public PagedResult<FunkoResponseDto> Funkos { get; set; } = new();
    public IReadOnlyList<ProveedorResponseDto> ProveedorRequests { get; set; } = [];
    public PagedResult<CategoriaDto> CategoriaResponses { get; set; } = new();
    [BindProperty(SupportsGet = true)]
    public FunkoFilterRequest Filter { get; set; } = new();
    public async Task OnGet() {
        if (!User.IsInRole("ADMIN")) {
            Filter = Filter with { IncludeDeleted = false };
        }   
        Funkos = await service.GetAll(Filter);
        ProveedorRequests = await proveedorService.GetAll();
        CategoriaResponses = await serviceCategoria.GetAll(new CategoriaFilterRequest { Size = 100 });
    }
    public async Task<IActionResult> OnPostEliminarAsync(long id) {
        if (User.Identity?.IsAuthenticated != true) {
            return Challenge();
        }
        var permiso = await auth.AuthorizeAsync(User, "RequireAdmin");
        if (!permiso.Succeeded) {
            return Forbid();
        }
        var eliminado = await service.Delete(id);
        if (eliminado.IsSuccess) {
            await cacheSalida.EvictByTagAsync("funkos", default);
        }

        if (eliminado.IsFailure) {
            TempData["Error"] = eliminado.Error.ToString();
        }
        return RedirectToPage();
    }
}   