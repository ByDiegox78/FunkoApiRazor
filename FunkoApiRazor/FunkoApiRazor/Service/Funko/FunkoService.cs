using CSharpFunctionalExtensions;
using FluentValidation;
using FunkoApiV._2.Dto;
using FunkoApiV._2.Dto.Common;
using FunkoApiV._2.Error;
using FunkoApiV._2.Infrastructure.Interfaces;
using FunkoApiV._2.Mapper;
using FunkoApiV._2.Models;
using FunkoApiV._2.Repository;
using FunkoApiV._2.Storage;
using FunkoApiV._2.Validator;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace FunkoApiV._2.Service;

public class FunkoService(
    IFunkoRepository repo,
    IProveedorRepository repoProveedor,
    ICategoriaRepository  repoCategoria,
    ILogger<FunkoService> log,
    IValidator<FunkoCreateRequest> createValidation,
    IValidator<FunkoUpdateRequest> updateValidation,
    IStorageService storage
    ) : IFunkoService, IScopedService {

    private readonly ILogger<FunkoService> _log = log ?? NullLogger<FunkoService>.Instance;
    private readonly IValidator<FunkoCreateRequest> _createValidation = createValidation ?? new FunkoCreateValidator();
    private readonly IValidator<FunkoUpdateRequest> _updateValidation = updateValidation ?? new FunkoUpdateValidator();
    private readonly IStorageService _storage = storage ?? new NoopStorageService();

    private sealed class NoopStorageService : IStorageService {
        public Task<Result<string, DomainError>> SaveFileAsync(IFormFile file, string folder) =>
            Task.FromResult(Result.Success<string, DomainError>(string.Empty));

        public Task<Result<bool, DomainError>> DeleteFileAsync(string relativePath) =>
            Task.FromResult(Result.Success<bool, DomainError>(true));
    }

    public async Task<PagedResult<FunkoResponseDto>> GetAll(FunkoFilterRequest filter) {
        _log.LogInformation("Buscando funkos con filtros {@Filter}", filter);
        var (items, total) = await repo.GetPagedAsync(filter);
        return new PagedResult<FunkoResponseDto> {
            Items = items.Select(f => f.ToDto()).ToList(),
            TotalCount = total,
            Page = filter.Page,
            PageSize = filter.Size
        };
    }

    public async Task<Result<FunkoResponseDto, DomainError>> GetById(long id) {
        _log.LogInformation("Obteniendo funko por id: {@Id}", id);
        return (await repo.GetByIdAsync(id)).Map(f => f.ToDto());
    }

    public async Task<Result<FunkoResponseDto, DomainError>> Add(FunkoCreateRequest request) {
        _log.LogInformation("Creando funko: {@Funko}", request);
        
        var validation = await _createValidation.ValidateAsync(request);
        if (!validation.IsValid) {
            _log.LogWarning("Validación fallida al crear funko: {@Errors}", validation.Errors);
            return Result.Failure<FunkoResponseDto, DomainError>(
                new ValidationError(validation.Errors[0].ErrorMessage));
        }
        if (await repo.ExisteByName(request.Name)) {
            _log.LogWarning("Validación fallida al crear funko {nombre} ya existe", request.Name);
            return Result.Failure<FunkoResponseDto, DomainError>(new Conflict("El nombre existe, introduzca un nuevo nombre"));
        }
        
        var categoria = await repoCategoria.GetById(request.CategoriaId);
        if (categoria.IsFailure)
            return Result.Failure<FunkoResponseDto, DomainError>(
                new Conflict("La categoría especificada no existe o está eliminada"));

        var proveedor = await repoProveedor.GetById(request.ProveedorId);
        if (proveedor.IsFailure)
            return Result.Failure<FunkoResponseDto, DomainError>(
                new Conflict("El proveedor especificado no existe o está eliminado"));

        
        var creado = await repo.CreateAsync(request.ToModel());
        return creado.Map(f => f.ToDto());
    }

    public async Task<Result<FunkoResponseDto, DomainError>> Update(long id, FunkoUpdateRequest request) {
        _log.LogInformation("Actualizando funko {Id}: {@Funko}", id, request);
        
        var validation = await _updateValidation.ValidateAsync(request);
        if (!validation.IsValid) {
            _log.LogWarning("Validación fallida al actualizar funko {Id}: {@Errors}", id, validation.Errors);
            return Result.Failure<FunkoResponseDto, DomainError>(
                new ValidationError(validation.Errors[0].ErrorMessage));
        }
        var funkoExistente = await repo.GetByIdAsync(id);
        if (funkoExistente.IsFailure)
            return Result.Failure<FunkoResponseDto, DomainError>(funkoExistente.Error);

        if (funkoExistente.Value.IsDeleted)
            return Result.Failure<FunkoResponseDto, DomainError>(
                new Conflict("No se puede actualizar un funko eliminado"));
        
        if (await repo.ExisteByName(request.Name, id)) {
            _log.LogWarning("Validación fallida al actualizar funko {nombre} ya existe", request.Name);
            return Result.Failure<FunkoResponseDto, DomainError>(new Conflict("El nombre existe, introduzca un nuevo nombre"));
        }

        var categoria = await repoCategoria.GetById(request.CategoriaId);
        if (categoria.IsFailure)
            return Result.Failure<FunkoResponseDto, DomainError>(
                new Conflict("La categoría especificada no existe o está eliminada"));

        var proveedor = await repoProveedor.GetById(request.ProveedorId);
        if (proveedor.IsFailure)
            return Result.Failure<FunkoResponseDto, DomainError>(
                new Conflict("El proveedor especificado no existe o está eliminado"));


        var actualizado = await repo.UpdateAsync(id, request.ToModel());
        return actualizado.Map(f => f.ToDto());
    }

    public async Task<Result<bool, DomainError>> Delete(long id) {
        _log.LogInformation("Eliminando funko: {@Id}", id);
        var funko = await repo.GetByIdAsync(id);
        if (funko.IsFailure) {
            return Result.Failure<bool, DomainError>(funko.Error);
        }
        var eliminado =  await repo.DeleteAsync(id);
        if (eliminado.IsFailure) {
            return eliminado;
        }
        if (!string.IsNullOrWhiteSpace(funko.Value.Imagen)
            && funko.Value.Imagen.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
            && !funko.Value.Imagen.EndsWith("/placeholder.png", StringComparison.OrdinalIgnoreCase)) {
            var borrado = await _storage.DeleteFileAsync(funko.Value.Imagen);
            if (borrado.IsFailure)
                _log.LogWarning("No se pudo eliminar la imagen del funko {Id}: {Error}", id, borrado.Error.Message);
        }
        return eliminado;
    }

    public Task<Result<string, DomainError>> UploadImagen(IFormFile file) =>
        _storage.SaveFileAsync(file, "funkos");

    public async Task<Result<FunkoResponseDto, DomainError>> UpdateImagen(long id, IFormFile file) {
        var funko = await repo.GetByIdAsync(id);
        if (funko.IsFailure)
            return Result.Failure<FunkoResponseDto, DomainError>(funko.Error);

        var guardada = await _storage.SaveFileAsync(file, "funkos");
        if (guardada.IsFailure)
            return Result.Failure<FunkoResponseDto, DomainError>(guardada.Error);

        var actualizado = await repo.SetImagenAsync(id, guardada.Value);
        if (actualizado.IsFailure) {
            var borrado = await _storage.DeleteFileAsync(guardada.Value);
            if (borrado.IsFailure)
                _log.LogError("No se pudo limpiar la imagen temporal {Imagen}: {Error}",
                    guardada.Value, borrado.Error.Message);
            return Result.Failure<FunkoResponseDto, DomainError>(actualizado.Error);
        }

        if (!string.IsNullOrWhiteSpace(funko.Value.Imagen)
            && funko.Value.Imagen.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
            && !funko.Value.Imagen.EndsWith("/placeholder.png", StringComparison.OrdinalIgnoreCase)) {
            {
                var borrado = await _storage.DeleteFileAsync(funko.Value.Imagen);
                if (borrado.IsFailure)
                    _log.LogWarning("La imagen anterior del funko {Id} no se pudo eliminar: {Error}",
                        id, borrado.Error.Message);
            }
        }

        return actualizado.Map(f => f.ToDto());
    }

    public Task<Result<bool, DomainError>> DeleteImagen(string? imagen) {
        if (string.IsNullOrWhiteSpace(imagen)
            || !imagen.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
            || imagen.EndsWith("/placeholder.png", StringComparison.OrdinalIgnoreCase)) {
            return Task.FromResult(Result.Success<bool, DomainError>(true));
        }

        return _storage.DeleteFileAsync(imagen);
    }
}
