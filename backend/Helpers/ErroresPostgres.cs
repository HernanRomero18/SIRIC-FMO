using System.Text.RegularExpressions;
using Npgsql;

namespace IncidenciasFmo.Api.Helpers;

/// <summary>Traduce los errores de PostgreSQL (SQLSTATE) a códigos HTTP y mensajes en español.</summary>
public static class ErroresPostgres
{
    /// <summary>Busca la PostgresException aunque EF Core la haya envuelto en otra excepción.</summary>
    public static PostgresException? Encontrar(Exception? error)
    {
        while (error != null)
        {
            if (error is PostgresException pg) return pg;
            error = error.InnerException;
        }
        return null;
    }

    public static int CodigoHttp(PostgresException ex) => ex.SqlState switch
    {
        "P0401" => 401,
        "P0403" => 403,
        "P0404" => 404,
        "P0409" or "23505" => 409,
        "P0422" or "23514" or "23503" => 422,
        _ => 400
    };

    public static string Mensaje(PostgresException ex)
    {
        var limpio = Regex.Replace(ex.MessageText ?? string.Empty, @"\s*\((?:RF|RN|RNF|RD|H)-\d+[^)]*\)", string.Empty).Trim();
        return ex.SqlState switch
        {
            "23505" when ex.ConstraintName == "uq_usuario_correo" => "Ya existe una cuenta registrada con ese correo electrónico.",
            "23505" => "Ya existe un registro duplicado con esos datos.",
            "23503" => "Uno de los valores seleccionados no existe en el catálogo.",
            "23514" => $"Dato fuera de los límites permitidos: {limpio}",
            _ => limpio
        };
    }
}
