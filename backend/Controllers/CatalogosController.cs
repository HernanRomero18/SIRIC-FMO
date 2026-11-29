using IncidenciasFmo.Api.Data;
using IncidenciasFmo.Api.Dtos;
using IncidenciasFmo.Api.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IncidenciasFmo.Api.Controllers;

/// <summary>
/// Catálogos del formulario de reporte: categorías, edificios, espacios, unidades,
/// tipos de comunidad y, solo para el supervisor, la lista de ordenanzas.
/// </summary>
[ApiController]
[Route("api/catalogos")]
[RequiereSesion]
public class CatalogosController : ControladorBase
{
    private readonly AppDbContext _context;

    public CatalogosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetCatalogos()
    {
        var categorias = await _context.Database
            .SqlQuery<CategoriaDto>($"""
                SELECT id_categoria             AS "IdCategoria",
                       nombre                   AS "Nombre",
                       descripcion              AS "Descripcion",
                       urgencia_sugerida::text  AS "UrgenciaSugerida"
                FROM categoria_dano
                WHERE activo
                ORDER BY id_categoria
                """)
            .ToListAsync();

        var edificios = await _context.Edificios
            .AsNoTracking()
            .Where(e => e.Activo)
            .OrderBy(e => e.IdEdificio)
            .Select(e => new EdificioDto
            {
                IdEdificio = e.IdEdificio,
                Codigo = e.Codigo,
                Nombre = e.Nombre,
                Descripcion = e.Descripcion
            })
            .ToListAsync();

        var ubicaciones = await _context.Ubicaciones
            .AsNoTracking()
            .Where(u => u.Activo && u.Edificio!.Activo)
            .OrderBy(u => u.IdEdificio).ThenBy(u => u.IdUbicacion)
            .Select(u => new UbicacionDto
            {
                IdUbicacion = u.IdUbicacion,
                IdEdificio = u.IdEdificio,
                CodigoEdificio = u.Edificio!.Codigo,
                Edificio = u.Edificio!.Nombre,
                Nombre = u.Nombre,
                Nivel = u.Nivel
            })
            .ToListAsync();

        var nombresUnidad = await _context.Database
            .SqlQuery<string>($"""SELECT unnest(enum_range(NULL::tipo_unidad))::text AS "Value" """)
            .ToListAsync();
        var nombresComunidad = await _context.Database
            .SqlQuery<string>($"""SELECT unnest(enum_range(NULL::tipo_comunidad))::text AS "Value" """)
            .ToListAsync();

        var ordenanzas = new List<OrdenanzaDto>();
        if (UsuarioActual.RolCodigo == "supervisor")
        {
            ordenanzas = await _context.Database
                .SqlQuery<OrdenanzaDto>($"""
                    SELECT id_usuario                 AS "IdUsuario",
                           nombre || ' ' || apellido  AS "NombreCompleto",
                           correo                     AS "Correo"
                    FROM usuario
                    WHERE tipo_comunidad = 'ordenanza' AND activo
                    ORDER BY nombre
                    """)
                .ToListAsync();
        }

        return Ok(new CatalogosDto
        {
            Categorias = categorias,
            Edificios = edificios,
            Ubicaciones = ubicaciones,
            Unidades = nombresUnidad
                .Select((nombre, i) => new UnidadDto { IdUnidad = i + 1, Nombre = nombre, Descripcion = $"Unidad de {nombre}" })
                .ToList(),
            TiposComunidad = nombresComunidad
                .Select((nombre, i) => new TipoComunidadDto { IdTipoComunidad = i + 1, Nombre = nombre })
                .ToList(),
            Ordenanzas = ordenanzas
        });
    }
}
