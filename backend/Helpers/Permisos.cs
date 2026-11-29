using IncidenciasFmo.Api.Dtos;

namespace IncidenciasFmo.Api.Helpers;

/// <summary>
/// Acciones que cada rol puede hacer sobre una incidencia (botones del detalle).
/// Los procedimientos de la base vuelven a validar cada acción.
/// </summary>
public static class Permisos
{
    public static List<string> AccionesDisponibles(UsuarioSesionDto usuario, IncidenciaDto incidencia)
    {
        var acciones = new List<string>();
        var abierta = incidencia.Estado != "finalizada" && incidencia.Estado != "descartada";
        var sinUnidad = string.IsNullOrEmpty(incidencia.UnidadDestino);

        switch (usuario.RolCodigo)
        {
            case "supervisor":
                if (abierta)
                    acciones.Add("asignar_urgencia");
                if (incidencia.Estado == "recibida")
                {
                    acciones.Add("redirigir");
                    if (sinUnidad)
                        acciones.Add("descartar");
                }
                if (incidencia.PendienteConformidad)
                    acciones.Add("registrar_conformidad");
                if (incidencia.Estado == "descartada" && !sinUnidad)
                    acciones.Add("reabrir");
                break;

            case "admin-df":
            case "admin-mant":
                if (incidencia.Urgencia != null && abierta)
                    acciones.Add("reajustar_urgencia");

                if (incidencia.UnidadDestino != usuario.Unidad)
                    break;

                if (incidencia.Estado == "recibida")
                {
                    acciones.Add("asignar");
                    acciones.Add("descartar");
                    if (usuario.RolCodigo == "admin-df")
                        acciones.Add("delegar_mantenimiento");
                }
                else if (incidencia.Estado == "asignada")
                {
                    acciones.Add("iniciar_proceso");
                    acciones.Add("descartar");
                }
                else if (incidencia.Estado == "en proceso")
                {
                    acciones.Add("finalizar");
                    acciones.Add("descartar");
                }
                break;
        }

        return acciones;
    }
}
