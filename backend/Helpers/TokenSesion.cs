using System.Security.Cryptography;
using System.Text;

namespace IncidenciasFmo.Api.Helpers;

/// <summary>Token de sesión: el navegador guarda el token y la tabla sesion solo su hash SHA-256.</summary>
public static class TokenSesion
{
    /// <summary>Genera un token aleatorio y su hash.</summary>
    public static (string Token, string Hash) GenerarToken()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return (token, CalcularHash(token));
    }

    /// <summary>Hash SHA-256 del token en hexadecimal.</summary>
    public static string CalcularHash(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>Lee el token del encabezado "Authorization: Bearer xxx". Devuelve null si no viene.</summary>
    public static string? ExtraerToken(string? encabezado)
    {
        if (string.IsNullOrWhiteSpace(encabezado) ||
            !encabezado.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = encabezado["Bearer ".Length..].Trim();
        return string.IsNullOrEmpty(token) ? null : token;
    }
}
