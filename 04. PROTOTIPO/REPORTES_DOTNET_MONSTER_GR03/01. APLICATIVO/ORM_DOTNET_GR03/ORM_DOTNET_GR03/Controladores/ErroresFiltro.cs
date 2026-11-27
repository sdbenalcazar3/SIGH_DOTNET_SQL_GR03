using System;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Linq;
using System.Web;
using System.Web.Management;
using System.Web.Mvc;
using ORM_DOTNET_GR03.Seguridad;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Controladores
{
    /// <summary>
    /// Convierte los errores en respuestas JSON con el campo "mensaje" (equivale a ErroresControlador
    /// con @RestControllerAdvice en Java). Se registra como filtro global en FilterConfig.
    /// </summary>
    public class ErroresFiltro : IExceptionFilter
    {
        public void OnException(ExceptionContext filterContext)
        {
            if (filterContext.ExceptionHandled)
            {
                return;
            }
            Exception ex = filterContext.Exception;
            bool esApi = SesionFiltro.Ruta(filterContext).StartsWith("/api/", StringComparison.OrdinalIgnoreCase);
            ActionResult resultado = null;

            var estado = ex as ExcepcionEstado;
            if (estado != null)
            {
                resultado = estado.Campos == null
                    ? RespuestaJson.Mensaje(estado.Estado, estado.Message)
                    : new RespuestaJson(estado.Estado, new { mensaje = estado.Message, campos = estado.Campos });
            }
            else if (ex is HttpAntiForgeryException && !esApi)
            {
                // El formulario expiro o se envio desde otra pagina: se vuelve a mostrar el login.
                resultado = new RedirectResult("~/login?expirada");
            }
            else if (esApi && ex is DbUpdateException)
            {
                resultado = RespuestaJson.Mensaje(409, "La operacion viola una restriccion: referencia inexistente, "
                    + "valor duplicado o registro utilizado por otra tabla.");
            }
            else if (esApi && ex is DbEntityValidationException)
            {
                var campos = ((DbEntityValidationException)ex).EntityValidationErrors
                    .SelectMany(e => e.ValidationErrors).Select(e => e.PropertyName).Distinct().OrderBy(c => c).ToList();
                resultado = new RespuestaJson(400, new { mensaje = "Revise los campos obligatorios y sus longitudes.", campos = campos });
            }
            else if (esApi && ex is HttpException && ((HttpException)ex).WebEventCode == WebEventCodes.RuntimeErrorPostTooLarge)
            {
                // Se supero maxRequestLength de Web.config antes de llegar a la accion (carga de fotos).
                resultado = RespuestaJson.Mensaje(413, "La imagen excede el tamano maximo permitido de 2 MB.");
            }
            else if (esApi && ex is ArgumentException)
            {
                // JsonValueProviderFactory lanza ArgumentException cuando el cuerpo no es un JSON valido.
                resultado = RespuestaJson.Mensaje(400, "El JSON contiene tipos o fechas invalidos.");
            }
            else if (esApi)
            {
                Registro.Advertencia("ErroresFiltro", ex.GetBaseException().Message);
                resultado = RespuestaJson.Mensaje(500, "No se pudo completar la operacion.");
            }

            if (resultado != null)
            {
                filterContext.Result = resultado;
                filterContext.ExceptionHandled = true;
            }
        }
    }
}
