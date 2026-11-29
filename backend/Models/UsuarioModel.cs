namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla usuario (Tabla 63 del diccionario de datos). Personas con cuenta.</summary>
public class UsuarioModel
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string ContrasenaHash { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string? TipoComunidad { get; set; }
    public string? Unidad { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaRegistro { get; set; }
}
