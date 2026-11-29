using IncidenciasFmo.Api.Data;
using IncidenciasFmo.Api.Dtos;
using IncidenciasFmo.Api.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace IncidenciasFmo.Api.Controllers;

/// <summary>
/// Gestión de cuentas, solo para el administrador de Desarrollo Físico.
/// No hay DELETE: las cuentas se desactivan y su historial se conserva.
/// </summary>
[ApiController]
[Route("api/cuentas")]
[RequiereSesion]
public class CuentasController : ControladorBase
{
    private readonly AppDbContext _context;

    public CuentasController(AppDbContext context)
    {
        _context = context;
    }

    // GET /api/cuentas: lista de cuentas (vista v_usuario, sin el hash de la contraseña)
    [HttpGet]
    public async Task<IActionResult> GetCuentas()
    {
        if (UsuarioActual.RolCodigo != "admin-df")
            return Prohibido("Usted no tiene acceso a esta función. Solo el administrador de Desarrollo Físico puede gestionar cuentas.");

        var cuentas = await _context.Database
            .SqlQuery<CuentaDto>($"""
                SELECT id_usuario            AS "IdUsuario",
                       nombre                AS "Nombre",
                       apellido              AS "Apellido",
                       nombre_completo       AS "NombreCompleto",
                       correo                AS "Correo",
                       departamento          AS "Departamento",
                       rol::text             AS "Rol",
                       tipo_comunidad::text  AS "TipoComunidad",
                       unidad::text          AS "Unidad",
                       activo                AS "Activo",
                       fecha_registro        AS "FechaRegistro"
                FROM v_usuario
                ORDER BY activo DESC, id_usuario ASC
                """)
            .ToListAsync();
        return Ok(cuentas);
    }

    // POST /api/cuentas: crea una cuenta institucional (201)
    [HttpPost]
    public async Task<IActionResult> CrearCuenta([FromBody] CrearCuentaRequest req)
    {
        if (UsuarioActual.RolCodigo != "admin-df")
            return Prohibido("Solo Desarrollo Físico puede crear cuentas institucionales.");

        if (string.IsNullOrWhiteSpace(req.Nombre) || string.IsNullOrWhiteSpace(req.Apellido) ||
            string.IsNullOrWhiteSpace(req.Correo) || string.IsNullOrWhiteSpace(req.Rol) ||
            string.IsNullOrWhiteSpace(req.Departamento) || string.IsNullOrWhiteSpace(req.ContrasenaTemporal))
        {
            return BadRequest(new MensajeDto("Todos los campos obligatorios deben completarse."));
        }

        if (req.ContrasenaTemporal.Length < 8)
            return BadRequest(new MensajeDto("La contraseña temporal debe tener al menos 8 caracteres."));

        var (rol, tipoComunidad, unidad) = NormalizarRol(req.Rol, req.TipoComunidad, req.Unidad);

        var ids = await _context.Database
            .SqlQueryRaw<int>("""
                SELECT fn_crear_cuenta(
                           @adminId,
                           btrim(@nombre),
                           btrim(@apellido),
                           btrim(@correo),
                           crypt(@pass, gen_salt('bf', 10)),
                           btrim(@depto),
                           @rol::tipo_rol,
                           @tipo::tipo_comunidad,
                           @unidad::tipo_unidad) AS "Value"
                """,
                new NpgsqlParameter("adminId", UsuarioActual.IdUsuario),
                Texto("nombre", req.Nombre),
                Texto("apellido", req.Apellido),
                Texto("correo", req.Correo),
                Texto("pass", req.ContrasenaTemporal),
                Texto("depto", req.Departamento),
                Texto("rol", rol),
                Texto("tipo", tipoComunidad),
                Texto("unidad", unidad))
            .ToListAsync();

        var id = ids.Single();
        return Created($"/api/cuentas/{id}",
            new { idUsuario = id, message = "Cuenta creada. Comparta la contraseña temporal por un medio seguro." });
    }

    // PUT /api/cuentas/{id}: modifica los datos y, opcionalmente, la contraseña en una transacción
    [HttpPut("{id:int}")]
    public async Task<IActionResult> EditarCuenta(int id, [FromBody] EditarCuentaRequest req)
    {
        if (UsuarioActual.RolCodigo != "admin-df")
            return Prohibido("Solo Desarrollo Físico puede editar cuentas.");

        if (!string.IsNullOrWhiteSpace(req.NuevaContrasena) && req.NuevaContrasena.Length < 8)
            return BadRequest(new MensajeDto("La nueva contraseña debe tener al menos 8 caracteres."));

        var (rol, tipoComunidad, unidad) = NormalizarRol(req.Rol, req.TipoComunidad, req.Unidad);
        var idAdmin = UsuarioActual.IdUsuario;

        await using var tx = await _context.Database.BeginTransactionAsync();

        await _context.Database.ExecuteSqlRawAsync("""
            CALL sp_modificar_cuenta(
                @adminId,
                @id,
                btrim(@nombre),
                btrim(@apellido),
                btrim(@correo),
                btrim(@depto),
                @rol::tipo_rol,
                @tipo::tipo_comunidad,
                @unidad::tipo_unidad)
            """,
            new NpgsqlParameter("adminId", idAdmin),
            new NpgsqlParameter("id", id),
            Texto("nombre", req.Nombre),
            Texto("apellido", req.Apellido),
            Texto("correo", req.Correo),
            Texto("depto", req.Departamento),
            Texto("rol", rol),
            Texto("tipo", tipoComunidad),
            Texto("unidad", unidad));

        if (!string.IsNullOrWhiteSpace(req.NuevaContrasena))
        {
            await _context.Database.ExecuteSqlAsync(
                $"CALL sp_cambiar_contrasena({idAdmin}, {id}, crypt({req.NuevaContrasena}, gen_salt('bf', 10)))");
        }

        await tx.CommitAsync();
        return Ok(new MensajeDto("Datos de la cuenta actualizados."));
    }

    // PATCH /api/cuentas/{id}/estado: desactiva o reactiva una cuenta
    [HttpPatch("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstadoCuenta(int id, [FromBody] CambiarEstadoCuentaRequest req)
    {
        if (UsuarioActual.RolCodigo != "admin-df")
            return Prohibido("Solo Desarrollo Físico puede desactivar o reactivar cuentas.");

        if (id == UsuarioActual.IdUsuario && !req.Activo)
            return BadRequest(new MensajeDto("No puede desactivar su propia cuenta mientras tiene sesión activa."));

        await _context.Database.ExecuteSqlAsync(
            $"CALL sp_cambiar_estado_cuenta({UsuarioActual.IdUsuario}, {id}, {req.Activo})");

        return Ok(new MensajeDto(req.Activo
            ? "Cuenta reactivada. La persona ya puede iniciar sesión nuevamente."
            : "Cuenta desactivada. Ya no puede iniciar sesión, pero su historial se conserva."));
    }

    // Deja tipo de comunidad solo al reportante y unidad solo al administrador
    private static (string Rol, string? TipoComunidad, string? Unidad) NormalizarRol(string rol, string? tipoComunidad, string? unidad)
    {
        var rolNorm = rol.Trim().ToLowerInvariant();
        string? tipo = rolNorm == "reportante"
            ? (string.IsNullOrWhiteSpace(tipoComunidad) ? "personal administrativo" : tipoComunidad.Trim().ToLowerInvariant())
            : null;
        string? unidadNorm = rolNorm == "administrador" && !string.IsNullOrWhiteSpace(unidad)
            ? unidad.Trim()
            : null;
        return (rolNorm, tipo, unidadNorm);
    }

    // Parámetro de texto; si el valor es nulo se envía NULL
    private static NpgsqlParameter Texto(string nombre, string? valor) =>
        new(nombre, NpgsqlDbType.Text) { Value = (object?)valor ?? DBNull.Value };
}
