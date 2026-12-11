using FunkoApiV._2.Dto;
using FunkoApiV._2.Dto.Common;
using FunkoApiV._2.Service;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FunkoApiRazor.Pages.Funkos;

public class Categorias(ICategoriaService serviceCategoria) : PageModel {
    public PagedResult<CategoriaDto> CategoriaResponses { get; set; } = new();

    public async Task OnGet() {
        CategoriaResponses = await serviceCategoria.GetAll(new CategoriaFilterRequest { Size = 100 });
    }
}