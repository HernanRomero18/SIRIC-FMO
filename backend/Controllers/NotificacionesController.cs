using IncidenciasFmo.Api.Data;
using IncidenciasFmo.Api.Dtos;
using IncidenciasFmo.Api.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IncidenciasFmo.Api.Controllers;

/// <summary>Avisos del usuario dentro de la plataforma.</summary>
[ApiController]
[Route("api/notificaciones")]
public class NotificacionesController : ControladorBase
{
    private readonly AppDbContext _context;

    public NotificacionesController(AppDbContext context)
    {
        _context = context;
    }

    // GET /api/notificaciones: se consulta cada 30 s, sin renovar la actividad
    [HttpGet]
    [RequiereSesion(RenovarActividad = false)]
    public async Task<IActionResult> GetNotificaciones()
    {
        var id = UsuarioActual.IdUsuario;
        var datos = await _context.Database
            .SqlQuery<NotificacionDto>($"""
                SELECT id_notificacion    AS "IdNotificacion",
                       id_incidencia      AS "IdIncidencia",
                       numero_referencia  AS "NumeroReferencia",
                       tipo::text         AS "Tipo",
                       mensaje            AS "Mensaje",
                       leida              AS "Leida",
                       fecha_creacion     AS "FechaCreacion"
                FROM fn_notificaciones({id}, FALSE)
                """)
            .ToListAsync();
        return Ok(datos);
    }

    // PATCH /api/notificaciones/leer-todas
    [HttpPatch("leer-todas")]
    [RequiereSesion]
    public async Task<IActionResult> MarcarTodasLeidas()
    {
        await _context.Database.ExecuteSqlAsync($"CALL sp_marcar_notificaciones_leidas({UsuarioActual.IdUsuario}, NULL)");
        return Ok(new MensajeDto("Todas las notificaciones fueron marcadas como leídas."));
    }

    // PATCH /api/notificaciones/{id}/leer
    [HttpPatch("{id:int}/leer")]
    [RequiereSesion]
    public async Task<IActionResult> MarcarLeida(int id)
    {
        var idUsuario = UsuarioActual.IdUsuario;
        await _context.Notificaciones
            .Where(n => n.IdNotificacion == id && n.IdUsuario == idUsuario && !n.Leida)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Leida, true));
        return Ok(new MensajeDto("Notificación leída."));
    }
}
