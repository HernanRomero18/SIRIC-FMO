namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla incidencia (Tabla 68). Tabla principal: cada fila es un reporte de daño.</summary>
public class IncidenciaModel
{
    public int IdIncidencia { get; set; }
    public string NumeroReferencia { get; set; } = string.Empty;
    public int? IdUsuarioReportante { get; set; }
    public string? NombreReportanteExterno { get; set; }
    public int IdUsuarioIngreso { get; set; }
    public string Departamento { get; set; } = string.Empty;
    public int IdCategoria { get; set; }
    public int IdUbicacion { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? UrgenciaPropuesta { get; set; }
    public string? Urgencia { get; set; }
    public string? UnidadDestino { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; }
    public string? CriterioCierre { get; set; }
    public DateTime? FechaCierre { get; set; }

    public UsuarioModel? Reportante { get; set; }
    public UsuarioModel? UsuarioIngreso { get; set; }
    public CategoriaDanoModel? Categoria { get; set; }
    public UbicacionModel? Ubicacion { get; set; }

    public ComprobanteModel? Comprobante { get; set; }
    public ICollection<EvidenciaModel> Evidencias { get; set; } = new List<EvidenciaModel>();
    public ICollection<HistorialEstadoModel> HistorialEstados { get; set; } = new List<HistorialEstadoModel>();
    public ICollection<HistorialUrgenciaModel> HistorialUrgencias { get; set; } = new List<HistorialUrgenciaModel>();
    public ICollection<RedireccionModel> Redirecciones { get; set; } = new List<RedireccionModel>();
    public ICollection<ConformidadModel> Conformidades { get; set; } = new List<ConformidadModel>();
    public ICollection<NotificacionModel> Notificaciones { get; set; } = new List<NotificacionModel>();
}
