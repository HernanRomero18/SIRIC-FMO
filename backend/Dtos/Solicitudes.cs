namespace IncidenciasFmo.Api.Dtos;

// DTOs de entrada: cuerpo (FromBody) de cada petición.

public record LoginRequest(string Correo, string Contrasena);

public record RegisterRequest(
    string Nombre,
    string Apellido,
    string Correo,
    string TipoComunidad,
    string Departamento,
    string Contrasena
);

public record UrgenciaRequest(string Nivel);

public record RedirigirRequest(string Unidad);

public record CambiarEstadoRequest(
    string EstadoNuevo,
    string? Criterio,
    string? Comentario
);

public record ConformidadRequest(
    bool Conforme,
    string? Observacion
);

public record CrearCuentaRequest(
    string Nombre,
    string Apellido,
    string Correo,
    string Rol,
    string? Unidad,
    string? TipoComunidad,
    string Departamento,
    string ContrasenaTemporal
);

public record EditarCuentaRequest(
    string Nombre,
    string Apellido,
    string Correo,
    string Rol,
    string? Unidad,
    string? TipoComunidad,
    string Departamento,
    string? NuevaContrasena
);

public record CambiarEstadoCuentaRequest(bool Activo);

public record CambiarContrasenaRequest(string ContrasenaActual, string ContrasenaNueva);
