namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla comprobante (Tabla 70). Relación 1:1 con incidencia.</summary>
public class ComprobanteModel
{
    public int IdComprobante { get; set; }
    public int IdIncidencia { get; set; }
    public DateTime FechaHoraEmision { get; set; }
    public int? TiempoGeneracionMs { get; set; }

    public IncidenciaModel? Incidencia { get; set; }
}
