namespace IncidenciasFmo.Api.Models;

/// <summary>Tabla notificacion (Tabla 75). Relación M:N "Notifica".</summary>
public class NotificacionModel
{
    public int IdNotificacion { get; set; }
    public int IdIncidencia { get; set; }
    public int IdUsuario { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public bool Leida { get; set; }
    public DateTime FechaCreacion { get; set; }

    public IncidenciaModel? Incidencia { get; set; }
    public UsuarioModel? Usuario { get; set; }
}
