namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla contador_referencia (Tabla 76). Consecutivo anual de INC-AAAA-NNNNNN.</summary>
public class ContadorReferenciaModel
{
    public short Anio { get; set; }
    public int UltimoNumero { get; set; }
}
