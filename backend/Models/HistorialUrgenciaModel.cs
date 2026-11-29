namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla historial_urgencia (Tabla 72). Relación M:N "Ajusta urgencia".</summary>
public class HistorialUrgenciaModel
{
    public int IdCambioUrgencia { get; set; }
    public int IdIncidencia { get; set; }
    public int IdUsuario { get; set; }
    public string? UrgenciaAnterior { get; set; }
    public string UrgenciaNueva { get; set; } = string.Empty;
    public DateTime FechaCambio { get; set; }

    public IncidenciaModel? Incidencia { get; set; }
    public UsuarioModel? Usuario { get; set; }
}
