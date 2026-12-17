using CSharpFunctionalExtensions;
using FunkoApiRazor.Extension;
using FunkoApiV._2.Dto;
using FunkoApiV._2.Error;
using FunkoApiV._2.Infrastructure.Interfaces;
using FunkoApiV._2.Models;

namespace FunkoApiRazor.Service.Carrito;

public class CarritoService(IHttpContextAccessor accessor) : ICarritoService, IScopedService {
    private string CartKey => $"Cart:{accessor.HttpContext?.User.Identity?.Name ?? "anon"}";

    private ISession Session => accessor.HttpContext?.Session ??
                                throw new InvalidOperationException("No hay httpContext disponible");

    public IReadOnlyList<CarritoModel> GetCarritos() =>
        Session.GetJson<List<CarritoModel>>(CartKey) ?? [];

    public Result<CarritoModel, DomainError> AddCarrito(FunkoResponseDto funko) {
        var lineas = GetCarritos().ToList();
        var existentes = lineas.FirstOrDefault(l => l.funkoId == funko.Id);
        var cantidadActual = existentes?.cantidad ?? 0;

        if (funko.Stock < 1 || cantidadActual >= funko.Stock) {
            return Result.Failure<CarritoModel, DomainError>(
                new BusinessRuleError($"No hay más stock disponible de {funko.Name} (máximo {funko.Stock})."));
        }

        CarritoModel carrito;
        if (existentes is null) {
            carrito = new CarritoModel(funko.Id, funko.Name, funko.Precio, 1);
            lineas.Add(carrito);
        } else {
            carrito = existentes with { name = funko.Name, price = funko.Precio, cantidad = existentes.cantidad + 1 };
            lineas[lineas.IndexOf(existentes)] = carrito;
        }

        Session.SetJson(CartKey, lineas);
        return Result.Success<CarritoModel, DomainError>(carrito);
    }

    public bool RemoveCarrito(long id) {
        var lineas = GetCarritos().ToList();
        var quitada = lineas.RemoveAll(l => l.funkoId == id) > 0;
        if (quitada) {
            Session.SetJson(CartKey, lineas);
        }

        return quitada;
    }

    public void Clear() => Session.Remove(CartKey);

    public int TotalCarritos =>  GetCarritos().Sum(c => c.cantidad);
}