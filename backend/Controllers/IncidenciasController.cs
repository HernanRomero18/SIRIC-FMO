using IncidenciasFmo.Api.Data;
using IncidenciasFmo.Api.Dtos;
using IncidenciasFmo.Api.Filters;
using IncidenciasFmo.Api.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace IncidenciasFmo.Api.Controllers;

/// <summary>
/// Ciclo de vida de las incidencias. Las consultas usan las funciones fn_* (visibilidad por rol
/// y unidad) y los cambios llaman a los procedimientos sp_*, que validan las reglas del negocio.
/// </summary>
[ApiController]
[Route("api/incidencias")]
[RequiereSesion]
public class IncidenciasController : ControladorBase
{
    private readonly AppDbContext _context;
    private readonly string _carpetaUploads;

    public IncidenciasController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _carpetaUploads = configuration["UploadsPath"] ?? "/app/uploads";
    }

    // ---------- Consultas ----------

    // GET /api/incidencias/panel: panel según el rol y la unidad
    [HttpGet("panel")]
    public async Task<IActionResult> GetPanel()
    {
        if (UsuarioActual.RolCodigo == "reportante")
            return Prohibido("No tiene permiso para ver el panel de incidencias.");

        var datos = await _context.Database
            .SqlQueryRaw<IncidenciaDto>(SelectIncidencias("fn_panel(@uid)", conConformidad: true),
                new NpgsqlParameter("uid", UsuarioActual.IdUsuario))
            .ToListAsync();
        return Ok(datos);
    }

    // GET /api/incidencias/mias: incidencias que reportó o ingresó la persona
    [HttpGet("mias")]
    public async Task<IActionResult> GetMisIncidencias()
    {
        var datos = await _context.Database
            .SqlQueryRaw<IncidenciaDto>(SelectIncidencias("fn_mis_incidencias(@uid)", conConformidad: false),
                new NpgsqlParameter("uid", UsuarioActual.IdUsuario))
            .ToListAsync();
        return Ok(datos);
    }

    // GET /api/incidencias/historial: historial filtrado y daños recurrentes
    [HttpGet("historial")]
    public async Task<IActionResult> GetHistorial(
        [FromQuery] int? idEdificio,
        [FromQuery] int? idCategoria,
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta)
    {
        var uid = UsuarioActual.IdUsuario;

        var incidencias = await _context.Database
            .SqlQueryRaw<IncidenciaDto>(
                SelectIncidencias("fn_historial(@uid, @edif, @cat, @desde, @hasta)", conConformidad: false),
                new NpgsqlParameter("uid", uid),
                Parametro("edif", NpgsqlDbType.Integer, idEdificio),
                Parametro("cat", NpgsqlDbType.Integer, idCategoria),
                Parametro("desde", NpgsqlDbType.Date, desde),
                Parametro("hasta", NpgsqlDbType.Date, hasta))
            .ToListAsync();

        var recurrentes = await _context.Database
            .SqlQueryRaw<RecurrenteDto>("""
                SELECT edificio   AS "Edificio",
                       categoria  AS "Categoria",
                       cantidad   AS "Cantidad",
                       recurrente AS "Recurrente"
                FROM fn_recurrentes(@uid, @desde, @hasta)
                WHERE recurrente
                """,
                new NpgsqlParameter("uid", uid),
                Parametro("desde", NpgsqlDbType.Date, desde),
                Parametro("hasta", NpgsqlDbType.Date, hasta))
            .ToListAsync();

        return Ok(new HistorialDto { Incidencias = incidencias, Recurrentes = recurrentes });
    }

    // GET /api/incidencias/{id o INC-AAAA-NNNNNN}: datos, fotos, línea de tiempo,
    // conformidades, comprobante y acciones permitidas
    [HttpGet("{idOrRef}")]
    public async Task<IActionResult> GetDetalle(string idOrRef)
    {
        var uid = UsuarioActual.IdUsuario;

        int? idEncontrado;
        if (int.TryParse(idOrRef, out var numero))
        {
            idEncontrado = numero;
        }
        else
        {
            var referencia = idOrRef.Trim().ToUpper();
            idEncontrado = await _context.Incidencias
                .AsNoTracking()
                .Where(i => i.NumeroReferencia.ToUpper() == referencia)
                .Select(i => (int?)i.IdIncidencia)
                .FirstOrDefaultAsync();
        }

        if (idEncontrado == null)
            return NotFound(new MensajeDto("La incidencia solicitada no existe."));
        var iid = idEncontrado.Value;

        var permisos = await _context.Database
            .SqlQuery<bool>($"""SELECT fn_puede_ver({uid}, {iid}) AS "Value" """)
            .ToListAsync();
        if (!permisos.FirstOrDefault())
        {
            var existe = await _context.Incidencias.AnyAsync(i => i.IdIncidencia == iid);
            return existe
                ? Prohibido("Usted no tiene acceso a esta incidencia.")
                : NotFound(new MensajeDto("La incidencia solicitada no existe."));
        }

        var incidencia = (await _context.Database
                .SqlQueryRaw<IncidenciaDto>(SelectIncidencias("fn_detalle_incidencia(@uid, @iid)", conConformidad: true),
                    new NpgsqlParameter("uid", uid),
                    new NpgsqlParameter("iid", iid))
                .ToListAsync())
            .FirstOrDefault();

        if (incidencia == null)
            return NotFound(new MensajeDto("La incidencia solicitada no existe."));

        var filasEvidencia = await _context.Database
            .SqlQuery<FilaEvidencia>($"""
                SELECT id_evidencia    AS "IdEvidencia",
                       nombre_archivo  AS "NombreArchivo",
                       ruta_archivo    AS "RutaArchivo",
                       formato::text   AS "Formato",
                       tamano_bytes    AS "TamanoBytes",
                       fecha_subida    AS "FechaSubida"
                FROM fn_evidencias({uid}, {iid})
                ORDER BY id_evidencia
                """)
            .ToListAsync();

        var evidencias = filasEvidencia.Select(e => new EvidenciaDto
        {
            IdEvidencia = e.IdEvidencia,
            NombreArchivo = e.NombreArchivo,
            RutaArchivo = e.RutaArchivo,
            Url = $"/api/incidencias/{iid}/evidencias/{e.IdEvidencia}",
            Formato = e.Formato,
            TipoMime = e.Formato,
            TamanoBytes = e.TamanoBytes,
            FechaSubida = e.FechaSubida
        }).ToList();

        var lineaTiempo = await _context.Database
            .SqlQuery<LineaTiempoDto>($"""
                SELECT fecha       AS "Fecha",
                       tipo        AS "Tipo",
                       detalle     AS "Detalle",
                       usuario     AS "Usuario",
                       comentario  AS "Comentario"
                FROM fn_linea_tiempo({uid}, {iid})
                ORDER BY fecha DESC, tipo DESC
                """)
            .ToListAsync();

        var conformidades = await _context.Conformidades
            .AsNoTracking()
            .Where(c => c.IdIncidencia == iid)
            .OrderByDescending(c => c.Fecha)
            .Select(c => new ConformidadDto
            {
                IdConformidad = c.IdConformidad,
                Conforme = c.Conforme,
                Observacion = c.Observacion,
                Usuario = c.Usuario!.Nombre + " " + c.Usuario.Apellido,
                Fecha = c.Fecha
            })
            .ToListAsync();

        var comprobante = await _context.Comprobantes
            .AsNoTracking()
            .Where(c => c.IdIncidencia == iid)
            .Select(c => new ComprobanteDto
            {
                IdComprobante = c.IdComprobante,
                FechaHoraEmision = c.FechaHoraEmision,
                TiempoGeneracionMs = c.TiempoGeneracionMs ?? 0
            })
            .FirstOrDefaultAsync();

        return Ok(new DetalleIncidenciaDto
        {
            Incidencia = incidencia,
            Evidencias = evidencias,
            LineaTiempo = lineaTiempo,
            Conformidades = conformidades,
            Comprobante = comprobante,
            AccionesPermitidas = Permisos.AccionesDisponibles(UsuarioActual, incidencia)
        });
    }

    // GET /api/incidencias/{id}/evidencias/{idEvidencia}: foto, solo para quien puede ver la incidencia
    [HttpGet("{id:int}/evidencias/{idEvidencia:int}")]
    public async Task<IActionResult> GetEvidencia(int id, int idEvidencia)
    {
        var uid = UsuarioActual.IdUsuario;
        var rutas = await _context.Database
            .SqlQuery<string>($"""
                SELECT ruta_archivo AS "Value"
                FROM fn_evidencias({uid}, {id})
                WHERE id_evidencia = {idEvidencia}
                """)
            .ToListAsync();

        var ruta = rutas.FirstOrDefault();
        if (ruta == null)
            return NotFound(new MensajeDto("La fotografía solicitada no existe."));

        return Fotografias.Respuesta(_carpetaUploads, ruta);
    }

    // ---------- Registro ----------

    // POST /api/incidencias (multipart): registra la incidencia y de 1 a 5 fotos en una transacción (201).
    // Si algo falla se revierte todo y se borran del disco las fotos ya guardadas.
    [HttpPost]
    [RequestSizeLimit(30_000_000)]
    public async Task<IActionResult> CrearIncidencia(
        [FromForm] int idCategoria,
        [FromForm] int idUbicacion,
        [FromForm] string descripcion,
        [FromForm] string departamento,
        [FromForm] int? idUsuarioReportante,
        [FromForm] string? nombreExterno,
        [FromForm] List<IFormFile> fotos)
    {
        var aNombreDeOtro = idUsuarioReportante.HasValue || !string.IsNullOrWhiteSpace(nombreExterno);
        if (aNombreDeOtro && UsuarioActual.RolCodigo != "supervisor")
            return Prohibido("Solo el supervisor puede registrar un reporte a nombre de un ordenanza.");

        var errorFotos = Fotografias.Validar(fotos);
        if (errorFotos != null)
            return BadRequest(new MensajeDto(errorFotos));

        var idIngreso = UsuarioActual.IdUsuario;
        var externo = string.IsNullOrWhiteSpace(nombreExterno) ? null : nombreExterno.Trim();
        var archivosGuardados = new List<string>();

        try
        {
            await using var tx = await _context.Database.BeginTransactionAsync();

            var ids = await _context.Database
                .SqlQueryRaw<int>("""
                    SELECT fn_registrar_incidencia(
                               @ingreso, @cat, @ubi, @desc, @depto, @rep, @ext, NULL) AS "Value"
                    """,
                    new NpgsqlParameter("ingreso", idIngreso),
                    new NpgsqlParameter("cat", idCategoria),
                    new NpgsqlParameter("ubi", idUbicacion),
                    Parametro("desc", NpgsqlDbType.Text, (descripcion ?? string.Empty).Trim()),
                    Parametro("depto", NpgsqlDbType.Varchar, (departamento ?? string.Empty).Trim()),
                    Parametro("rep", NpgsqlDbType.Integer, idUsuarioReportante),
                    Parametro("ext", NpgsqlDbType.Varchar, externo))
                .ToListAsync();
            var nuevoId = ids.Single();

            var numeroReferencia = await _context.Incidencias
                .Where(i => i.IdIncidencia == nuevoId)
                .Select(i => i.NumeroReferencia)
                .FirstAsync();

            for (int n = 0; n < fotos.Count; n++)
            {
                var foto = await Fotografias.GuardarAsync(fotos[n], _carpetaUploads, numeroReferencia, n + 1);
                archivosGuardados.Add(foto.RutaFisica);

                await _context.Database.ExecuteSqlAsync($"""
                    SELECT fn_agregar_evidencia({nuevoId}, {idIngreso}, {foto.NombreOriginal},
                           {foto.RutaBaseDatos}, {foto.TipoMime}::formato_imagen, {foto.TamanoBytes}, NULL)
                    """);
            }

            await tx.CommitAsync();

            return Created($"/api/incidencias/{nuevoId}", new IncidenciaCreadaDto
            {
                IdIncidencia = nuevoId,
                NumeroReferencia = numeroReferencia,
                Message = "Reporte registrado y comprobante emitido."
            });
        }
        catch
        {
            Fotografias.Eliminar(archivosGuardados);
            throw;
        }
    }

    // ---------- Cambios (procedimientos almacenados) ----------

    // PATCH /api/incidencias/{id}/urgencia: asigna o reajusta la urgencia
    [HttpPatch("{id:int}/urgencia")]
    public async Task<IActionResult> AsignarUrgencia(int id, [FromBody] UrgenciaRequest req)
    {
        var nivel = (req.Nivel ?? string.Empty).Trim().ToLowerInvariant();
        await _context.Database.ExecuteSqlAsync(
            $"CALL sp_asignar_urgencia({id}, {nivel}::nivel_urgencia, {UsuarioActual.IdUsuario}, NULL)");
        return Ok(new MensajeDto("Nivel de urgencia guardado en el historial."));
    }

    // PATCH /api/incidencias/{id}/unidad: redirige (supervisor) o delega (Desarrollo Físico)
    [HttpPatch("{id:int}/unidad")]
    public async Task<IActionResult> Redirigir(int id, [FromBody] RedirigirRequest req)
    {
        var unidad = (req.Unidad ?? string.Empty).Trim();
        await _context.Database.ExecuteSqlAsync(
            $"CALL sp_redirigir({id}, {unidad}::tipo_unidad, {UsuarioActual.IdUsuario}, NULL)");
        return Ok(new MensajeDto($"Reporte dirigido a {unidad}."));
    }

    // PATCH /api/incidencias/{id}/estado: cambia el estado (criterio de cierre al finalizar o descartar)
    [HttpPatch("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] CambiarEstadoRequest req)
    {
        var estado = (req.EstadoNuevo ?? string.Empty).Trim().ToLowerInvariant();
        await _context.Database.ExecuteSqlRawAsync(
            "CALL sp_cambiar_estado(@iid, @estado::estado_incidencia, @uid, @criterio, @coment, NULL)",
            new NpgsqlParameter("iid", id),
            Parametro("estado", NpgsqlDbType.Text, estado),
            new NpgsqlParameter("uid", UsuarioActual.IdUsuario),
            Parametro("criterio", NpgsqlDbType.Text, string.IsNullOrWhiteSpace(req.Criterio) ? null : req.Criterio.Trim()),
            Parametro("coment", NpgsqlDbType.Varchar, string.IsNullOrWhiteSpace(req.Comentario) ? null : req.Comentario.Trim()));
        return Ok(new MensajeDto($"Estado actualizado a {estado}."));
    }

    // POST /api/incidencias/{id}/conformidad: registra la conformidad; si no es conforme, se reabre (201)
    [HttpPost("{id:int}/conformidad")]
    public async Task<IActionResult> RegistrarConformidad(int id, [FromBody] ConformidadRequest req)
    {
        var observacion = string.IsNullOrWhiteSpace(req.Observacion) ? null : req.Observacion.Trim();
        await _context.Database.ExecuteSqlRawAsync(
            "CALL sp_registrar_conformidad(@iid, @conforme, @uid, @obs, NULL)",
            new NpgsqlParameter("iid", id),
            new NpgsqlParameter("conforme", req.Conforme),
            new NpgsqlParameter("uid", UsuarioActual.IdUsuario),
            Parametro("obs", NpgsqlDbType.Varchar, observacion));

        return StatusCode(StatusCodes.Status201Created, new MensajeDto(req.Conforme
            ? "Conformidad registrada con su usuario y fecha."
            : "Incidencia marcada como no conforme y reabierta en estado en proceso."));
    }

    // ---------- Apoyo ----------

    /// <summary>
    /// SELECT de las columnas de v_incidencia con los nombres de IncidenciaDto.
    /// "origen" es texto fijo del programa; los valores siempre van como parámetros.
    /// </summary>
    private static string SelectIncidencias(string origen, bool conConformidad)
    {
        var pendiente = conConformidad ? "(estado = 'finalizada' AND conformidad = 'Pendiente')" : "FALSE";

        return $"""
            SELECT id_incidencia             AS "IdIncidencia",
                   numero_referencia         AS "NumeroReferencia",
                   id_categoria              AS "IdCategoria",
                   categoria                 AS "Categoria",
                   id_edificio               AS "IdEdificio",
                   edificio                  AS "Edificio",
                   id_ubicacion              AS "IdUbicacion",
                   espacio                   AS "Espacio",
                   ubicacion                 AS "Ubicacion",
                   estado::text              AS "Estado",
                   urgencia::text            AS "Urgencia",
                   urgencia_propuesta::text  AS "UrgenciaPropuesta",
                   unidad_destino::text      AS "UnidadDestino",
                   unidad_mostrada           AS "UnidadMostrada",
                   id_usuario_reportante     AS "IdUsuarioReportante",
                   reportante                AS "Reportante",
                   reportante_sin_cuenta     AS "ReportanteSinCuenta",
                   id_usuario_ingreso        AS "IdUsuarioIngreso",
                   ingresado_por             AS "IngresadoPor",
                   departamento              AS "Departamento",
                   descripcion               AS "Descripcion",
                   fecha_registro            AS "FechaRegistro",
                   criterio_cierre           AS "CriterioCierre",
                   fecha_cierre              AS "FechaCierre",
                   fecha_comprobante         AS "FechaComprobante",
                   tiempo_generacion_ms      AS "TiempoGeneracionMs",
                   total_fotos               AS "TotalFotos",
                   conformidad               AS "Conformidad",
                   CASE estado::text
                       WHEN 'recibida'   THEN 1
                       WHEN 'asignada'   THEN 2
                       WHEN 'en proceso' THEN 3
                       WHEN 'finalizada' THEN 4
                       WHEN 'descartada' THEN 5
                       ELSE 1
                   END                       AS "OrdenEstado",
                   CASE COALESCE(urgencia, urgencia_propuesta)::text
                       WHEN 'alta'  THEN 3
                       WHEN 'media' THEN 2
                       WHEN 'baja'  THEN 1
                       ELSE 0
                   END                       AS "OrdenUrgencia",
                   {pendiente}               AS "PendienteConformidad"
            FROM {origen}
            """;
    }

    /// <summary>Parámetro con tipo explícito; si el valor es nulo se envía NULL.</summary>
    private static NpgsqlParameter Parametro(string nombre, NpgsqlDbType tipo, object? valor) =>
        new(nombre, tipo) { Value = valor ?? DBNull.Value };
}
