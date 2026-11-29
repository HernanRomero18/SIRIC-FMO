using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace IncidenciasFmo.Api.Helpers;

/// <summary>Datos de una fotografía ya guardada en disco.</summary>
public record FotoGuardada(string NombreOriginal, string RutaBaseDatos, string RutaFisica, string TipoMime, int TamanoBytes);

/// <summary>Validación, guardado y entrega de las fotos de evidencia (en la base solo se guarda la ruta).</summary>
public static class Fotografias
{
    public const int MaxFotos = 5;
    public const long MaxBytes = 5_242_880;

    private static readonly string[] TiposPermitidos = { "image/jpeg", "image/png", "image/webp" };

    /// <summary>Devuelve el mensaje de error, o null si las fotos cumplen RF-04.</summary>
    public static string? Validar(List<IFormFile>? fotos)
    {
        if (fotos == null || fotos.Count == 0)
            return "Debe adjuntar al menos 1 fotografía del daño.";

        if (fotos.Count > MaxFotos)
            return $"Una incidencia admite como máximo {MaxFotos} fotografías.";

        foreach (var f in fotos)
        {
            if (!TiposPermitidos.Contains(f.ContentType.ToLowerInvariant()))
                return $"El archivo {f.FileName} no es válido. Solo se aceptan fotos JPG, PNG o WebP.";

            if (f.Length <= 0 || f.Length > MaxBytes)
                return $"La fotografía {f.FileName} supera el máximo permitido de 5 MB.";
        }

        return null;
    }

    public static async Task<FotoGuardada> GuardarAsync(IFormFile archivo, string carpetaUploads, string numeroReferencia, int indice)
    {
        var anio = DateTime.Now.Year.ToString();
        var carpeta = Path.Combine(carpetaUploads, anio);
        Directory.CreateDirectory(carpeta);

        var mime = archivo.ContentType.ToLowerInvariant();
        var extension = mime switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => ".jpg"
        };

        var nombreArchivo = $"{numeroReferencia}-{indice}-{Guid.NewGuid().ToString("N")[..6]}{extension}";
        var rutaFisica = Path.Combine(carpeta, nombreArchivo);

        await using (var stream = new FileStream(rutaFisica, FileMode.Create))
        {
            await archivo.CopyToAsync(stream);
        }

        var nombreOriginal = archivo.FileName.Length > 140 ? archivo.FileName[..140] : archivo.FileName;
        return new FotoGuardada(nombreOriginal, $"uploads/{anio}/{nombreArchivo}", rutaFisica, mime, (int)archivo.Length);
    }

    /// <summary>Borra del disco las fotos de un registro que no se pudo guardar (la transacción se revirtió).</summary>
    public static void Eliminar(IEnumerable<string> rutasFisicas)
    {
        foreach (var ruta in rutasFisicas)
        {
            try
            {
                if (File.Exists(ruta))
                    File.Delete(ruta);
            }
            catch
            {
                // Un archivo que no se pudo borrar no debe interrumpir la respuesta de error
            }
        }
    }

    /// <summary>Devuelve la foto; si no existe en disco (datos de prueba), una imagen SVG de reemplazo.</summary>
    public static IActionResult Respuesta(string carpetaUploads, string rutaBaseDatos)
    {
        var rutaRelativa = rutaBaseDatos.StartsWith("uploads/") ? rutaBaseDatos["uploads/".Length..] : rutaBaseDatos;
        var raiz = Path.GetFullPath(carpetaUploads);
        var rutaFisica = Path.GetFullPath(Path.Combine(raiz, rutaRelativa));

        // La ruta debe quedar dentro de la carpeta de uploads
        if (rutaFisica.StartsWith(raiz + Path.DirectorySeparatorChar, StringComparison.Ordinal) && File.Exists(rutaFisica))
        {
            var mime = Path.GetExtension(rutaFisica).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };
            return new PhysicalFileResult(rutaFisica, mime);
        }

        var etiqueta = WebUtility.HtmlEncode(Path.GetFileName(rutaRelativa));
        var svg = $@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""640"" height=""480"" viewBox=""0 0 640 480"">
  <defs>
    <pattern id=""diag"" width=""24"" height=""24"" patternTransform=""rotate(45)"" patternUnits=""userSpaceOnUse"">
      <rect width=""12"" height=""24"" fill=""#dfe8e4""/>
      <rect x=""12"" width=""12"" height=""24"" fill=""#edf3f0""/>
    </pattern>
  </defs>
  <rect width=""640"" height=""480"" fill=""url(#diag)""/>
  <rect x=""32"" y=""32"" width=""576"" height=""416"" rx=""10"" fill=""none"" stroke=""#9fb0a9"" stroke-width=""2"" stroke-dasharray=""8 6""/>
  <text x=""320"" y=""225"" text-anchor=""middle"" font-family=""sans-serif"" font-size=""22"" font-weight=""bold"" fill=""#1e4038"">Evidencia fotográfica de prueba</text>
  <text x=""320"" y=""262"" text-anchor=""middle"" font-family=""monospace"" font-size=""18"" fill=""#4d5a55"">{etiqueta}</text>
  <text x=""320"" y=""296"" text-anchor=""middle"" font-family=""sans-serif"" font-size=""14"" fill=""#4d5a55"">UES-FMO · Registro de infraestructura</text>
</svg>";
        return new ContentResult { Content = svg, ContentType = "image/svg+xml; charset=utf-8" };
    }
}
