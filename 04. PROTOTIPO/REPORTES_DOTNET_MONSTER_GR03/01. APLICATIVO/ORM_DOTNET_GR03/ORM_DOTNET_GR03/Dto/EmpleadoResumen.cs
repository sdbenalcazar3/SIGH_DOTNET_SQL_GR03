namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>Resumen de empleado para el modal Listar y el navegador de registros del TabPage.</summary>
    public class EmpleadoResumen
    {
        public string CodigoPersona { get; set; }
        public string CodigoExterno { get; set; }
        public string Apellidos { get; set; }
        public string Nombres { get; set; }
        public string Funcion { get; set; }
        public string NumeroDocumento { get; set; }
        public string Correo { get; set; }
        public string Foto { get; set; }
        public string CodigoDepartamento { get; set; }
        public string Departamento { get; set; }
        public string CodigoCargo { get; set; }
        public string Cargo { get; set; }
        public bool? Activo { get; set; }
        public long TotalAcademicos { get; set; }
        public long TotalFamiliares { get; set; }
    }
}
