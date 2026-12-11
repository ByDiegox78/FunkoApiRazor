using FunkoApiRazor.Service.Carrito;

namespace FunkoApiV._2.Models;

public record CarritoModel(long funkoId, string name, decimal price, int cantidad) {
    public decimal GetPrice => price * cantidad;
}
