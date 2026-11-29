using IncidenciasFmo.Api.Data;
using IncidenciasFmo.Api.Dtos;
using IncidenciasFmo.Api.Filters;
using IncidenciasFmo.Api.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IncidenciasFmo.Api.Controllers;

/// <summary>Inicio y cierre de sesión, registro de reportantes y cambio de contraseña.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControladorBase
{
    private readonly AppDbContext _context;

    public AuthController(AppDbContext context)
    {
        _context = context;
    }

    // POST /api/auth/login: valida la contraseña con crypt() y abre una sesión
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Correo) || string.IsNullOrWhiteSpace(req.Contrasena))
            return BadRequest(new MensajeDto("Escriba su correo electrónico y contraseña."));

        var filas = await _context.Database
            .SqlQuery<FilaAcceso>($"""
                SELECT u.id_usuario                AS "IdUsuario",
                       u.nombre                    AS "Nombre",
                       u.apellido                  AS "Apellido",
                       u.correo                    AS "Correo",
                       u.departamento              AS "Departamento",
                       u.activo                    AS "Activo",
                       (u.contrasena_hash = crypt({req.Contrasena}, u.contrasena_hash)) AS "PasswordOk",
                       u.rol::text                 AS "Rol",
                       u.unidad::text              AS "Unidad",
                       u.tipo_comunidad::text      AS "TipoComunidad"
                FROM usuario u
                WHERE u.correo = lower(btrim({req.Correo}))
                LIMIT 1
                """)
            .ToListAsync();
        var fila = filas.FirstOrDefault();

        if (fila == null || !fila.PasswordOk)
            return Unauthorized(new MensajeDto("El correo o la contraseña no son correctos."));

        if (!fila.Activo)
            return Unauthorized(new MensajeDto("Esta cuenta está desactivada. Comuníquese con Desarrollo Físico."));

        var (token, hash) = TokenSesion.GenerarToken();
        await _context.Database
            .SqlQuery<long>($"""SELECT fn_iniciar_sesion({fila.IdUsuario}, {hash}) AS "Value" """)
            .ToListAsync();

        var usuario = new UsuarioSesionDto
        {
            IdUsuario = fila.IdUsuario,
            Nombre = fila.Nombre,
            Apellido = fila.Apellido,
            Correo = fila.Correo,
            Departamento = fila.Departamento,
            Activo = fila.Activo,
            Rol = fila.Rol,
            Unidad = fila.Unidad,
            TipoComunidad = fila.TipoComunidad
        };

        return Ok(new LoginRespuestaDto
        {
            Token = token,
            Usuario = usuario,
            SinLeer = await ContarAvisosSinLeerAsync(usuario.IdUsuario)
        });
    }

    // POST /api/auth/register: crea una cuenta de reportante (201)
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Nombre) || string.IsNullOrWhiteSpace(req.Apellido) ||
            string.IsNullOrWhiteSpace(req.Correo) || string.IsNullOrWhiteSpace(req.TipoComunidad) ||
            string.IsNullOrWhiteSpace(req.Departamento) || string.IsNullOrWhiteSpace(req.Contrasena))
        {
            return BadRequest(new MensajeDto("Complete todos los campos obligatorios para crear su cuenta."));
        }

        if (req.Contrasena.Length < 8)
            return BadRequest(new MensajeDto("La contraseña debe tener al menos 8 caracteres."));

        var ids = await _context.Database
            .SqlQuery<int>($"""
                SELECT fn_registrar_reportante(
                           btrim({req.Nombre}),
                           btrim({req.Apellido}),
                           btrim({req.Correo}),
                           crypt({req.Contrasena}, gen_salt('bf', 10)),
                           btrim({req.Departamento}),
                           lower(btrim({req.TipoComunidad}))::tipo_comunidad) AS "Value"
                """)
            .ToListAsync();

        return StatusCode(StatusCodes.Status201Created,
            new { idUsuario = ids.Single(), message = "Su cuenta fue creada. Ya puede iniciar sesión." });
    }

    // GET /api/auth/me: usuario de la sesión y avisos sin leer (consulta automática cada 30 s)
    [HttpGet("me")]
    [RequiereSesion(RenovarActividad = false)]
    public async Task<IActionResult> Me()
    {
        return Ok(new SesionActualDto
        {
            Usuario = UsuarioActual,
            SinLeer = await ContarAvisosSinLeerAsync(UsuarioActual.IdUsuario)
        });
    }

    // DELETE /api/auth/sesion: cierra la sesión (204)
    [HttpDelete("sesion")]
    public async Task<IActionResult> CerrarSesion()
    {
        var token = TokenSesion.ExtraerToken(Request.Headers.Authorization);
        if (token != null)
        {
            var hash = TokenSesion.CalcularHash(token);
            await _context.Database.ExecuteSqlAsync($"CALL sp_cerrar_sesion({hash})");
        }
        return NoContent();
    }

    // PATCH /api/auth/cambiar-contrasena: cambia la contraseña propia y cierra sus sesiones
    [HttpPatch("cambiar-contrasena")]
    [RequiereSesion]
    public async Task<IActionResult> CambiarContrasena([FromBody] CambiarContrasenaRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.ContrasenaActual) || string.IsNullOrWhiteSpace(req.ContrasenaNueva))
            return BadRequest(new MensajeDto("Complete ambos campos."));

        if (req.ContrasenaNueva.Length < 8)
            return BadRequest(new MensajeDto("La nueva contraseña debe tener al menos 8 caracteres."));

        var id = UsuarioActual.IdUsuario;
        var coincide = await _context.Database
            .SqlQuery<bool>($"""
                SELECT (contrasena_hash = crypt({req.ContrasenaActual}, contrasena_hash)) AS "Value"
                FROM usuario
                WHERE id_usuario = {id}
                """)
            .ToListAsync();

        if (!coincide.FirstOrDefault())
            return BadRequest(new MensajeDto("La contraseña actual no es correcta."));

        await _context.Database.ExecuteSqlAsync(
            $"CALL sp_cambiar_contrasena({id}, {id}, crypt({req.ContrasenaNueva}, gen_salt('bf', 10)))");
        return Ok(new MensajeDto("Contraseña actualizada correctamente."));
    }

    // Cantidad de avisos sin leer del usuario
    private Task<int> ContarAvisosSinLeerAsync(int idUsuario) =>
        _context.Notificaciones.CountAsync(n => n.IdUsuario == idUsuario && !n.Leida);
}
