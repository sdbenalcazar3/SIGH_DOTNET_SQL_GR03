namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>Datos basicos de una persona asignada a un cargo (ventana "Ver personal").</summary>
    public class PersonalCargo
    {
        public PersonalCargo(string codigoPersona, string nombres, string apellidos,
                             string departamento, string funcion, string correo, bool? activo)
        {
            CodigoPersona = codigoPersona;
            Nombres = nombres;
            Apellidos = apellidos;
            Departamento = departamento;
            Funcion = funcion;
            Correo = correo;
            Activo = activo;
        }

        public string CodigoPersona { get; private set; }
        public string Nombres { get; private set; }
        public string Apellidos { get; private set; }
        public string Departamento { get; private set; }
        public string Funcion { get; private set; }
        public string Correo { get; private set; }
        public bool? Activo { get; private set; }
    }
}
