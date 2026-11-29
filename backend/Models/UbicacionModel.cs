namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla ubicacion (Tabla 66). Espacios dentro de cada edificio.</summary>
public class UbicacionModel
{
    public int IdUbicacion { get; set; }
    public int IdEdificio { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Nivel { get; set; }
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }

    public EdificioModel? Edificio { get; set; }
}
