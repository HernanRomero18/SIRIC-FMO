namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla categoria_dano (Tabla 67). Tipos de daño del catálogo.</summary>
public class CategoriaDanoModel
{
    public int IdCategoria { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? UrgenciaSugerida { get; set; }
    public bool Activo { get; set; }
}
