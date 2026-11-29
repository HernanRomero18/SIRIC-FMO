namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla redireccion (Tabla 73). Relación M:N "Redirige".</summary>
public class RedireccionModel
{
    public int IdRedireccion { get; set; }
    public int IdIncidencia { get; set; }
    public int IdUsuario { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string? UnidadOrigen { get; set; }
    public string UnidadDestino { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }

    public IncidenciaModel? Incidencia { get; set; }
    public UsuarioModel? Usuario { get; set; }
}
