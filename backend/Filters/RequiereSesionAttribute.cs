using IncidenciasFmo.Api.Data;
using IncidenciasFmo.Api.Dtos;
using IncidenciasFmo.Api.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace IncidenciasFmo.Api.Filters;

/// <summary>
/// Filtro [RequiereSesion]: valida el token antes de la acción y deja el usuario en
/// HttpContext.Items (ControladorBase.UsuarioActual). Responde 401 si no hay sesión válida.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequiereSesionAttribute : Attribute, IAsyncActionFilter
{
    public const string ClaveUsuario = "UsuarioActual";

    /// <summary>false en las consultas automáticas de avisos, que no cuentan como actividad.</summary>
    public bool RenovarActividad { get; set; } = true;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var token = TokenSesion.ExtraerToken(context.HttpContext.Request.Headers.Authorization);
        if (token == null)
        {
            context.Result = new UnauthorizedObjectResult(new MensajeDto("Debe iniciar sesión."));
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var hash = TokenSesion.CalcularHash(token);

        var filas = await db.Database
            .SqlQuery<FilaSesion>($"""
                SELECT activa AS "Activa",
                       (ultima_actividad < LOCALTIMESTAMP - INTERVAL '30 minutes') AS "Expirada"
                FROM sesion
                WHERE token_hash = {hash}
                LIMIT 1
                """)
            .ToListAsync();
        var sesion = filas.FirstOrDefault();

        var ids = RenovarActividad
            ? await db.Database.SqlQuery<int>($"""SELECT id_usuario AS "Value" FROM fn_validar_sesion({hash})""").ToListAsync()
            : await db.Database.SqlQuery<int>($"""SELECT id_usuario AS "Value" FROM fn_consultar_sesion({hash})""").ToListAsync();

        if (ids.Count == 0)
        {
            var expiro = sesion != null && sesion.Activa && sesion.Expirada;
            context.Result = expiro
                ? new UnauthorizedObjectResult(new { expired = true, message = "Su sesión se cerró porque pasaron 30 minutos sin actividad." })
                : new UnauthorizedObjectResult(new MensajeDto("Debe iniciar sesión."));
            return;
        }

        var idUsuario = ids[0];
        var usuarios = await db.Database
            .SqlQuery<UsuarioSesionDto>($"""
                SELECT id_usuario            AS "IdUsuario",
                       nombre                AS "Nombre",
                       apellido              AS "Apellido",
                       correo                AS "Correo",
                       departamento          AS "Departamento",
                       activo                AS "Activo",
                       rol::text             AS "Rol",
                       unidad::text          AS "Unidad",
                       tipo_comunidad::text  AS "TipoComunidad"
                FROM usuario
                WHERE id_usuario = {idUsuario}
                """)
            .ToListAsync();
        var usuario = usuarios.FirstOrDefault();

        if (usuario == null || !usuario.Activo)
        {
            context.Result = new UnauthorizedObjectResult(new MensajeDto("Debe iniciar sesión."));
            return;
        }

        context.HttpContext.Items[ClaveUsuario] = usuario;
        await next();
    }
}
