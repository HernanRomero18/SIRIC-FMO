using IncidenciasFmo.Api.Dtos;
using IncidenciasFmo.Api.Filters;
using Microsoft.AspNetCore.Mvc;

namespace IncidenciasFmo.Api.Controllers;

/// <summary>Clase base de los controladores: da acceso al usuario de la sesión.</summary>
public abstract class ControladorBase : ControllerBase
{
    /// <summary>Usuario de la sesión. Solo existe en acciones marcadas con [RequiereSesion].</summary>
    protected UsuarioSesionDto UsuarioActual =>
        HttpContext.Items[RequiereSesionAttribute.ClaveUsuario] as UsuarioSesionDto
        ?? throw new InvalidOperationException("La acción no tiene el filtro [RequiereSesion].");

    /// <summary>Respuesta 403 con mensaje en español.</summary>
    protected ObjectResult Prohibido(string mensaje) =>
        StatusCode(StatusCodes.Status403Forbidden, new MensajeDto(mensaje));
}
