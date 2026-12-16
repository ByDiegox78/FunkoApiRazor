using FluentValidation;
using FluentValidation.AspNetCore;
using FunkoApiV._2.Dto;
using FunkoApiV._2.Dto.Common;
using FunkoApiV._2.Dto.Proveedor;
using FunkoApiV._2.Mapper;
using FunkoApiV._2.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace FunkoApiRazor.Pages.Funkos;
[Authorize(Policy = "RequireAdmin")]
public class Edit(
    IFunkoService service, 
    IValidator<FunkoUpdateRequest> validator , 
    ICategoriaService serviceCategoria, 
    IOutputCacheStore  cacheSalida,
    IProveedorService proveedorService) : PageModel {
    [BindProperty] public FunkoUpdateRequest Funko { get; set; } = new();
    public IReadOnlyList<ProveedorResponseDto> ProveedorResponse { get; set; } = [];
    public PagedResult<CategoriaDto> CategoriaResponses { get; set; } = new();
    [BindProperty] public IFormFile? ArchivoImagen { get; set; }
    
    public async Task<IActionResult> OnGetAsync(long id) {
        await CargarListasAsync();
        var funko = await service.GetById(id);
        if (funko.IsFailure) {
            TempData["Error"] = funko.Error.ToString();
            return RedirectToPage("/Funkos/IndexModel");
        }

        Funko = new FunkoUpdateRequest {
            Name = funko.Value.Name,
            Precio = funko.Value.Precio,
            Stock = funko.Value.Stock,
            Imagen = funko.Value.Imagen,
            CategoriaId = funko.Value.CategoriaId,
            ProveedorId = funko.Value.ProveedorId
        };
        return Page();
    }
    public async Task<IActionResult> OnPost(long id) {
        var result = await validator.ValidateAsync(Funko);
        result.AddToModelState(ModelState, "Funko");
        if (!ModelState.IsValid) {
            await CargarListasAsync();
            return Page();
        }
        var actualizado = await service.Update(id, Funko);

        if (actualizado.IsFailure) {
            TempData["Error"] = actualizado.Error.ToString();
            return RedirectToPage("/Funkos/IndexModel");
        }
        if (ArchivoImagen is { Length: > 0 }) {
            var img = await service.UpdateImagen(id, ArchivoImagen);
            if (img.IsFailure) {
                TempData["Error"] = img.Error.Message;
                return RedirectToPage("/Funkos/IndexModel");
            }
        }
        await cacheSalida.EvictByTagAsync("funkos", default);
        TempData["Exito"] = $"Producto \"{actualizado.Value.Name}\" actualizado correctamente";
        return RedirectToPage("/Funkos/IndexModel");
    }
    private async Task CargarListasAsync() {
        ProveedorResponse = await proveedorService.GetAll();
        CategoriaResponses = await serviceCategoria.GetAll(new CategoriaFilterRequest { Size = 100 });
    }
}