using System;

namespace ORM_DOTNET_GR03.Dto.Reporte
{
    /// <summary>Formatos de exportacion soportados por el modulo de reportes SIGH GR03.</summary>
    public enum FormatoReporte
    {
        Pdf,
        Xlsx
    }

    /// <summary>Extension, tipo MIME y conversion de texto para FormatoReporte.</summary>
    public static class FormatoReporteInfo
    {
        public static string Extension(this FormatoReporte formato)
        {
            return formato == FormatoReporte.Pdf ? "pdf" : "xlsx";
        }

        public static string TipoMime(this FormatoReporte formato)
        {
            return formato == FormatoReporte.Pdf
                ? "application/pdf"
                : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        }

        /// <summary>Nombre del formato que entiende LocalReport.Render.</summary>
        public static string FormatoRender(this FormatoReporte formato)
        {
            return formato == FormatoReporte.Pdf ? "PDF" : "EXCELOPENXML";
        }

        /// <summary>
        /// Convierte el parametro "formato" de la URL (sin distinguir mayusculas). Nulo o vacio devuelve PDF.
        /// Cualquier otro valor distinto de pdf o xlsx lanza ArgumentException.
        /// </summary>
        public static FormatoReporte Desde(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
            {
                return FormatoReporte.Pdf;
            }
            string normalizado = valor.Trim().ToLowerInvariant();
            if (normalizado == "pdf")
            {
                return FormatoReporte.Pdf;
            }
            if (normalizado == "xlsx")
            {
                return FormatoReporte.Xlsx;
            }
            throw new ArgumentException("Formato de reporte no valido: '" + valor.Trim()
                + "'. Los formatos permitidos son pdf y xlsx.");
        }
    }
}
