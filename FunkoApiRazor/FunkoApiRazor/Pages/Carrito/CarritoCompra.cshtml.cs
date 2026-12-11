using FunkoApiRazor.Service.Carrito;
using FunkoApiV._2.Dto;
using FunkoApiV._2.Models;
using FunkoApiV._2.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FunkoApiRazor.Pages.Carrito;
[Authorize]
public class CarritoCompra(ICarritoService carrito, IFunkoService service) : PageModel {
    public IReadOnlyList<CarritoModel> Lineas { get; private set; } = [];
    public void OnGet() => Lineas = carrito.GetCarritos();

    public async Task<IActionResult> OnPostAddLineaAsync(long id) {
        var item = await service.GetById(id);
        if (item.IsFailure) {
            TempData["Error"] = item.Error.ToString();
            return RedirectToPage("/Funkos/IndexModel");
        }
        var cantidadEnCarrito = carrito.GetCarritos().FirstOrDefault(l => l.funkoId == id)?.cantidad ?? 0;
        if (cantidadEnCarrito >= item.Value.Stock) {
            TempData["Error"] = $"No hay más stock disponible de {item.Value.Name} (máximo {item.Value.Stock}).";
            return RedirectToPage("/Funkos/IndexModel");
        }
        var linea = carrito.AddCarrito(item.Value);
        TempData["Exito"] = $"{linea.name} se a añadido al carrito";
        return RedirectToPage();
    }

    public IActionResult OnPostQuitar(long id) {
        var removed = carrito.RemoveCarrito(id);
        TempData[removed ? "Exito" : "Error"] = removed
            ? "Fumko retirado del carrito"
            : "Este funko ya no estaba en el carrito";
        return RedirectToPage();
    }

    public IActionResult OnPostVaciar() {
        carrito.Clear();
        TempData["Exito"] = "Carrito vaciado";
        return RedirectToPage();
    }
}