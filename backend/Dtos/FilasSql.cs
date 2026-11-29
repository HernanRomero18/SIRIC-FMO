namespace IncidenciasFmo.Api.Dtos;

// Filas de consultas SQL escritas a mano (Database.SqlQuery<T>); no se envían al navegador.

/// <summary>Datos de la cuenta y si la contraseña escrita coincide.</summary>
public class FilaAcceso
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public bool PasswordOk { get; set; }
    public string Rol { get; set; } = string.Empty;
    public string? Unidad { get; set; }
    public string? TipoComunidad { get; set; }
}

/// <summary>Si la sesión sigue activa y si pasaron 30 minutos sin actividad.</summary>
public class FilaSesion
{
    public bool Activa { get; set; }
    public bool Expirada { get; set; }
}

/// <summary>Fotografía devuelta por fn_evidencias.</summary>
public class FilaEvidencia
{
    public int IdEvidencia { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string RutaArchivo { get; set; } = string.Empty;
    public string Formato { get; set; } = string.Empty;
    public int TamanoBytes { get; set; }
    public DateTime FechaSubida { get; set; }
}
