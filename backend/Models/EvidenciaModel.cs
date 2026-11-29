namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla evidencia (Tabla 69). Fotografías del daño, de 1 a 5 por incidencia.</summary>
public class EvidenciaModel
{
    public int IdEvidencia { get; set; }
    public int IdIncidencia { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string RutaArchivo { get; set; } = string.Empty;
    public string Formato { get; set; } = string.Empty;
    public int TamanoBytes { get; set; }
    public DateTime FechaSubida { get; set; }

    public IncidenciaModel? Incidencia { get; set; }
}
