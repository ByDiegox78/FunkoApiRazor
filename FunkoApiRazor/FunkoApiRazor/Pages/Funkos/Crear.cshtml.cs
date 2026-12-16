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
    
    public async Task<IActionResult> OnPostAsync()
    {
        // DataAnnotations ya se ejecutaron solas al enlazar el modelo con [BindProperty].
        var resultado = await validator.ValidateAsync(Funko);
        resultado.AddToModelState(ModelState, "Funko");

        // Se decide si el formulario vale ANTES de convertirlo y de escribir en disco: un
        // formulario inválido no se convierte ni guarda ficheros.
        if (!ModelState.IsValid) {
            await CargarListasAsync();
            return Page();
        }
        if (ArchivoImagen is { Length: > 0 }) {
            var subida = await service.UploadImagen(ArchivoImagen);
            if (subida.IsFailure) {
                ModelState.AddModelError(nameof(ArchivoImagen), subida.Error.Message);
                await CargarListasAsync();
                return Page();
            }
            Funko = Funko with { Imagen = subida.Value };
        }
        var creado = await service.Add(Funko);

        if (creado.IsFailure) {
            ModelState.AddModelError(string.Empty, creado.Error.Message);
            await CargarListasAsync();
            return Page();
        }
        await cacheSalida.EvictByTagAsync("funkos", default);
        TempData["Exito"] = $"Funko \"{creado.Value.Name}\" creado correctamente";
        return RedirectToPage("/Funkos/IndexModel");
    }
    private async Task CargarListasAsync() {
        ProveedorResponse = await proveedorService.GetAll();
        CategoriaResponses = await serviceCategoria.GetAll(new CategoriaFilterRequest { Size = 100 });
    }
}