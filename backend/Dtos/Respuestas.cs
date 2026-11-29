using System.Text.Json.Serialization;

namespace IncidenciasFmo.Api.Dtos;

// DTOs de salida: lo que devuelve cada endpoint (en JSON camelCase, igual que core/models.ts).

// ---------- Sesión ----------

/// <summary>Usuario de la sesión, con su nombre completo y código de rol calculados.</summary>
public class UsuarioSesionDto
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string? Unidad { get; set; }
    public string? TipoComunidad { get; set; }

    [JsonIgnore]
    public bool Activo { get; set; }

    public string NombreCompleto => $"{Nombre} {Apellido}".Trim();

    public string RolCodigo => Rol switch
    {
        "supervisor" => "supervisor",
        "administrador" when Unidad == "Desarrollo Físico" => "admin-df",
        "administrador" when Unidad == "Mantenimiento" => "admin-mant",
        _ => "reportante"
    };
}

public class LoginRespuestaDto
{
    public string Token { get; set; } = string.Empty;
    public UsuarioSesionDto Usuario { get; set; } = new();
    public int SinLeer { get; set; }
}

public class SesionActualDto
{
    public UsuarioSesionDto Usuario { get; set; } = new();
    public int SinLeer { get; set; }
}

// ---------- Catálogos ----------

public class CategoriaDto
{
    public int IdCategoria { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? UrgenciaSugerida { get; set; }
}

public class EdificioDto
{
    public int IdEdificio { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
}

public class UbicacionDto
{
    public int IdUbicacion { get; set; }
    public int IdEdificio { get; set; }
    public string CodigoEdificio { get; set; } = string.Empty;
    public string Edificio { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Nivel { get; set; }
}

public class UnidadDto
{
    public int IdUnidad { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

public class TipoComunidadDto
{
    public int IdTipoComunidad { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class OrdenanzaDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
}

public class CatalogosDto
{
    public List<CategoriaDto> Categorias { get; set; } = new();
    public List<EdificioDto> Edificios { get; set; } = new();
    public List<UbicacionDto> Ubicaciones { get; set; } = new();
    public List<UnidadDto> Unidades { get; set; } = new();
    public List<TipoComunidadDto> TiposComunidad { get; set; } = new();
    public List<OrdenanzaDto> Ordenanzas { get; set; } = new();
}

// ---------- Incidencias ----------

public class IncidenciaDto
{
    public int IdIncidencia { get; set; }
    public string NumeroReferencia { get; set; } = string.Empty;
    public int IdCategoria { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public int IdEdificio { get; set; }
    public string Edificio { get; set; } = string.Empty;
    public int IdUbicacion { get; set; }
    public string Espacio { get; set; } = string.Empty;
    public string Ubicacion { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int OrdenEstado { get; set; }
    public string? Urgencia { get; set; }
    public string? UrgenciaPropuesta { get; set; }
    public int OrdenUrgencia { get; set; }
    public string? UnidadDestino { get; set; }
    public string UnidadMostrada { get; set; } = string.Empty;
    public int? IdUsuarioReportante { get; set; }
    public string Reportante { get; set; } = string.Empty;
    public bool ReportanteSinCuenta { get; set; }
    public int IdUsuarioIngreso { get; set; }
    public string IngresadoPor { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; }
    public string? CriterioCierre { get; set; }
    public DateTime? FechaCierre { get; set; }
    public DateTime? FechaComprobante { get; set; }
    public int? TiempoGeneracionMs { get; set; }
    public long TotalFotos { get; set; }
    public string? Conformidad { get; set; }
    public bool PendienteConformidad { get; set; }
}

public class EvidenciaDto
{
    public int IdEvidencia { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string RutaArchivo { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Formato { get; set; } = string.Empty;
    public string TipoMime { get; set; } = string.Empty;
    public int TamanoBytes { get; set; }
    public DateTime FechaSubida { get; set; }
}

public class LineaTiempoDto
{
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Detalle { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string? Comentario { get; set; }
}

public class ConformidadDto
{
    public int IdConformidad { get; set; }
    public bool Conforme { get; set; }
    public string? Observacion { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
}

public class ComprobanteDto
{
    public int IdComprobante { get; set; }
    public DateTime FechaHoraEmision { get; set; }
    public int TiempoGeneracionMs { get; set; }
}

public class DetalleIncidenciaDto
{
    public IncidenciaDto Incidencia { get; set; } = new();
    public List<EvidenciaDto> Evidencias { get; set; } = new();
    public List<LineaTiempoDto> LineaTiempo { get; set; } = new();
    public List<ConformidadDto> Conformidades { get; set; } = new();
    public ComprobanteDto? Comprobante { get; set; }
    public List<string> AccionesPermitidas { get; set; } = new();
}

public class RecurrenteDto
{
    public string Edificio { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public long Cantidad { get; set; }
    public bool Recurrente { get; set; }
}

public class HistorialDto
{
    public List<IncidenciaDto> Incidencias { get; set; } = new();
    public List<RecurrenteDto> Recurrentes { get; set; } = new();
}

public class IncidenciaCreadaDto
{
    public int IdIncidencia { get; set; }
    public string NumeroReferencia { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

// ---------- Estadísticas ----------

public class GrupoEstadisticaDto
{
    public string Grupo { get; set; } = string.Empty;
    public long Cantidad { get; set; }
}

public class TotalesDto
{
    public long Reportadas { get; set; }
    public long Abiertas { get; set; }
    public long Finalizadas { get; set; }
    public long Descartadas { get; set; }
}

public class EstadisticasDto
{
    public TotalesDto Totales { get; set; } = new();
    public List<GrupoEstadisticaDto> PorCategoria { get; set; } = new();
    public List<GrupoEstadisticaDto> PorEdificio { get; set; } = new();
    public List<GrupoEstadisticaDto> PorUbicacion { get; set; } = new();
    public List<GrupoEstadisticaDto> PorEstado { get; set; } = new();
    public List<RecurrenteDto> Recurrentes { get; set; } = new();
}

// ---------- Notificaciones y cuentas ----------

public class NotificacionDto
{
    public int IdNotificacion { get; set; }
    public int IdIncidencia { get; set; }
    public string NumeroReferencia { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public bool Leida { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class CuentaDto
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string? TipoComunidad { get; set; }
    public string? Unidad { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaRegistro { get; set; }
}

// ---------- Mensajes simples ----------

public record MensajeDto(string Message);
