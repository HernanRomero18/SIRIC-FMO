namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla sesion (Tabla 64). Una fila por inicio de sesión (RNF-07).</summary>
public class SesionModel
{
    public long IdSesion { get; set; }
    public int IdUsuario { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime UltimaActividad { get; set; }
    public bool Activa { get; set; }

    public UsuarioModel? Usuario { get; set; }
}
