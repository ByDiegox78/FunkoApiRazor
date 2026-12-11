using FunkoApiV._2.Dto;
using FunkoApiV._2.Models;

namespace FunkoApiRazor.Service.Carrito;

public interface ICarritoService {
    IReadOnlyList<CarritoModel> GetCarritos();
    CarritoModel AddCarrito(FunkoResponseDto funko);
    bool RemoveCarrito(long id);
    void Clear();
    int TotalCarritos { get; }
}