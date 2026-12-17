using FluentValidation;
using FluentValidation.AspNetCore;
using FunkoApiV._2.Dto;
using FunkoApiV._2.Dto.Common;
using FunkoApiV._2.Dto.Proveedor;
using FunkoApiV._2.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace FunkoApiRazor.Pages.Funkos;
[Authorize(Policy = "RequireAdmin")]
public class Crear(
    IFunkoService service, 
    IValidator<FunkoCreateRequest> validator, 
    ICategoriaService serviceCategoria, 
    IProveedorService proveedorService,
    IOutputCacheStore cacheSalida) : PageModel {

    [BindProperty] public FunkoCreateRequest Funko { get; set; } = new();
    public IReadOnlyList<ProveedorResponseDto> ProveedorResponse { get; set; } = [];
    public PagedResult<CategoriaDto> CategoriaResponses { get; set; } = new();
    [BindProperty] public IFormFile? ArchivoImagen { get; set; }
    
    public async Task OnGet() {
        await CargarListasAsync();
    }
    
    public async Task<IActionResult> OnPostAsync() {
        var resultado = await validator.ValidateAsync(Funko);
        resultado.AddToModelState(ModelState, "Funko");
        
        if (!ModelState.IsValid) {
            await CargarListasAsync();
            return Page();
        }

        string? imagenSubida = null;
        if (ArchivoImagen is {Length: > 0}) {
            var subida = await service.UploadImagen(ArchivoImagen);
            if (subida.IsFailure) {
                ModelState.AddModelError(nameof(ArchivoImagen), subida.Error.Message);
                await CargarListasAsync();
                return Page();
            }
            imagenSubida = subida.Value;
            Funko = Funko with { Imagen = imagenSubida };
        }
        var creada = await service.Add(Funko);
        if (creada.IsFailure) {
            if (imagenSubida is not null)
                await service.DeleteImagen(imagenSubida);
            ModelState.AddModelError(string.Empty, creada.Error.Message);
            await CargarListasAsync();
            return Page();
        }
        await cacheSalida.EvictByTagAsync("funkos", default);
        TempData["Exito"] = $"Funko \"{creada.Value.Name}\" creado correctamente";
        return RedirectToPage("/Funkos/IndexModel");
    }
    private async Task CargarListasAsync() {
        ProveedorResponse = await proveedorService.GetAll();
        CategoriaResponses = await serviceCategoria.GetAll(new CategoriaFilterRequest { Size = 100 });
    }
}