using System.Data;
using IncidenciasFmo.Api.Data;
using IncidenciasFmo.Api.Dtos;
using IncidenciasFmo.Api.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace IncidenciasFmo.Api.Controllers;

/// <summary>Reportes estadísticos y daños recurrentes, filtrables por rango de fechas.</summary>
[ApiController]
[Route("api/estadisticas")]
[RequiereSesion]
public class EstadisticasController : ControladorBase
{
    private readonly AppDbContext _context;

    public EstadisticasController(AppDbContext context)
    {
        _context = context;
    }

    // GET /api/estadisticas?desde=&hasta=: todas las consultas en una transacción REPEATABLE READ
    [HttpGet]
    public async Task<IActionResult> GetEstadisticas([FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta)
    {
        var id = UsuarioActual.IdUsuario;

        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);

        var porCategoria = await ContarPorAsync(id, "categoria", desde, hasta);
        var porEdificio = await ContarPorAsync(id, "edificio", desde, hasta);
        var porUbicacion = await ContarPorAsync(id, "ubicacion", desde, hasta);
        var porEstado = await ContarPorAsync(id, "estado", desde, hasta);

        var recurrentes = await _context.Database
            .SqlQueryRaw<RecurrenteDto>("""
                SELECT edificio   AS "Edificio",
                       categoria  AS "Categoria",
                       cantidad   AS "Cantidad",
                       recurrente AS "Recurrente"
                FROM fn_recurrentes(@uid, @desde, @hasta)
                WHERE recurrente
                LIMIT 15
                """,
                new NpgsqlParameter("uid", id),
                Fecha("desde", desde),
                Fecha("hasta", hasta))
            .ToListAsync();

        await tx.CommitAsync();

        long reportadas = porEstado.Sum(x => x.Cantidad);
        long finalizadas = porEstado.FirstOrDefault(x => x.Grupo == "finalizada")?.Cantidad ?? 0;
        long descartadas = porEstado.FirstOrDefault(x => x.Grupo == "descartada")?.Cantidad ?? 0;

        return Ok(new EstadisticasDto
        {
            Totales = new TotalesDto
            {
                Reportadas = reportadas,
                Abiertas = reportadas - finalizadas - descartadas,
                Finalizadas = finalizadas,
                Descartadas = descartadas
            },
            PorCategoria = porCategoria,
            PorEdificio = porEdificio,
            PorUbicacion = porUbicacion,
            PorEstado = porEstado,
            Recurrentes = recurrentes
        });
    }

    // Conteo agrupado con fn_estadisticas
    private Task<List<GrupoEstadisticaDto>> ContarPorAsync(int idUsuario, string agrupar, DateOnly? desde, DateOnly? hasta) =>
        _context.Database
            .SqlQueryRaw<GrupoEstadisticaDto>("""
                SELECT grupo AS "Grupo", cantidad AS "Cantidad"
                FROM fn_estadisticas(@uid, @agrupar, @desde, @hasta)
                """,
                new NpgsqlParameter("uid", idUsuario),
                new NpgsqlParameter("agrupar", agrupar),
                Fecha("desde", desde),
                Fecha("hasta", hasta))
            .ToListAsync();

    // Parámetro de fecha opcional (DATE o NULL)
    private static NpgsqlParameter Fecha(string nombre, DateOnly? valor) =>
        new(nombre, NpgsqlDbType.Date) { Value = (object?)valor ?? DBNull.Value };
}
