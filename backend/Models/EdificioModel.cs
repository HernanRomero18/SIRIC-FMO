namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla edificio (Tabla 65). Edificios y áreas del campus.</summary>
public class EdificioModel
{
    public int IdEdificio { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }

    public ICollection<UbicacionModel> Ubicaciones { get; set; } = new List<UbicacionModel>();
}
