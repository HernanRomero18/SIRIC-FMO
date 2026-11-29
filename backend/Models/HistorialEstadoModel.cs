namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla historial_estado (Tabla 71). Relación M:N "Cambia estado" entre usuario e incidencia.</summary>
public class HistorialEstadoModel
{
    public int IdHistorial { get; set; }
    public int IdIncidencia { get; set; }
    public int IdUsuario { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = string.Empty;
    public DateTime FechaCambio { get; set; }
    public string? Comentario { get; set; }

    public IncidenciaModel? Incidencia { get; set; }
    public UsuarioModel? Usuario { get; set; }
}
