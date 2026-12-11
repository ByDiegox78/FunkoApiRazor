using System.ComponentModel.DataAnnotations;

namespace FunkoApiV._2.Models.ViewModels;

public class LoginInput {
    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Clave de la cuenta, pintada con puntos en el navegador.</summary>
    [Required(ErrorMessage = "La clave es obligatoria")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Si la cookie de identidad debe durar más allá de cerrar el navegador.</summary>
    [Display(Name = "Recordarme")]
    public bool RememberMe { get; set; }

    /// <summary>Página a la que volver tras entrar; si no es local, se ignora.</summary>
    public string? ReturnUrl { get; set; }
}