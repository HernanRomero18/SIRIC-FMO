namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla conformidad (Tabla 74). Relación M:N "Verifica".</summary>
public class ConformidadModel
{
    public int IdConformidad { get; set; }
    public int IdIncidencia { get; set; }
    public int IdUsuario { get; set; }
    public bool Conforme { get; set; }
    public string? Observacion { get; set; }
    public DateTime Fecha { get; set; }

    public IncidenciaModel? Incidencia { get; set; }
    public UsuarioModel? Usuario { get; set; }
}
