using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ORM_DOTNET_GR03.Dto;
using ORM_DOTNET_GR03.Modelo;
using ORM_DOTNET_GR03.Repositorio;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Servicio
{
    /// <summary>
    /// Mantenimiento de cargos (PECAR_CARGO). PECAR_CARGO es un catalogo independiente: la relacion con
    /// los departamentos es indirecta a traves de PEPER_PERSON (cargo y departamento de cada persona).
    /// </summary>
    public class CargoServicio : CrudServicio<Cargo>
    {
        private static readonly Regex CODIGO = new Regex("^[A-Z0-9]{3}$");
        private static readonly Regex CODIGO_CORRELATIVO = new Regex(@"^C(\d{2})$");
        private static readonly Regex ESPACIOS = new Regex(@"\s+");
        private static readonly Regex DIGITO = new Regex(@"\d");
        private const int MAXIMO_CORRELATIVO = 99;

        private readonly CargoRepositorio repositorio;
        private readonly PersonaRepositorio personaRepositorio;

        public CargoServicio(CargoRepositorio repositorio, PersonaRepositorio personaRepositorio)
            : base(repositorio, c => c.CodigoCargo)
        {
            this.repositorio = repositorio;
            this.personaRepositorio = personaRepositorio;
        }

        /// <summary>
        /// Listado del ListBox con filtros combinables.
        /// q: texto a buscar en codigo o nombre (sin distinguir mayusculas); nulo o vacio no filtra.
        /// activo: estado; nulo no filtra.
        /// departamento: PEDEP_CODIGO, SIN_PERSONAL o nulo/vacio para todos.
        /// </summary>
        public List<CargoResumen> ListarResumen(string q, bool? activo, string departamento)
        {
            string depto = departamento == null ? string.Empty : departamento.Trim().ToUpperInvariant();
            string texto = string.IsNullOrWhiteSpace(q) ? null : q.Trim().ToLowerInvariant();
            List<Cargo> cargos = repositorio.Filtrar(texto, !activo.HasValue, activo ?? false, depto);

            Dictionary<string, int> totales = personaRepositorio.ContarPersonalPorCargo();
            var departamentos = new Dictionary<string, List<string>>();
            foreach (DepartamentoDeCargo fila in personaRepositorio.DepartamentosDistintosPorCargo())
            {
                List<string> lista;
                if (!departamentos.TryGetValue(fila.CodigoCargo, out lista))
                {
                    lista = new List<string>();
                    departamentos.Add(fila.CodigoCargo, lista);
                }
                lista.Add(fila.CodigoDepartamento + " - " + fila.Nombre);
            }

            return cargos
                .OrderBy(c => c.CodigoCargo, StringComparer.Ordinal)
                .Select(c =>
                {
                    int total;
                    List<string> deps;
                    return new CargoResumen(c.CodigoCargo, c.Nombre, c.Activo,
                        totales.TryGetValue(c.CodigoCargo, out total) ? total : 0,
                        departamentos.TryGetValue(c.CodigoCargo, out deps) ? deps : new List<string>());
                })
                .ToList();
        }

        /// <summary>Personal asignado (PEPER_PERSON) al cargo indicado, ordenado por apellidos.</summary>
        public List<PersonalCargo> Personal(string codigo)
        {
            string normalizado = NormalizarCodigo(codigo);
            Buscar(normalizado);
            return personaRepositorio.ListarPorCargoOrdenadoPorApellidos(normalizado)
                .Select(p => new PersonalCargo(p.CodigoPersona, p.Nombres, p.Apellidos,
                    p.Departamento == null ? null : p.Departamento.Nombre, p.Funcion, p.Correo, p.Activo))
                .ToList();
        }

        /// <summary>
        /// Siguiente codigo Cxx: maximo + 1 mientras el maximo sea menor que 99; si ya existe C99,
        /// el primer hueco libre de C01..C99. Con los 99 codigos ocupados responde 409.
        /// </summary>
        public string GenerarSiguienteCodigo()
        {
            var usados = new HashSet<int>();
            foreach (string codigo in repositorio.ListarCodigos())
            {
                Match coincidencia = CODIGO_CORRELATIVO.Match((codigo ?? string.Empty).Trim().ToUpperInvariant());
                if (coincidencia.Success)
                {
                    usados.Add(int.Parse(coincidencia.Groups[1].Value));
                }
            }
            int maximo = usados.Count == 0 ? 0 : usados.Max();
            if (maximo < MAXIMO_CORRELATIVO)
            {
                return "C" + (maximo + 1).ToString("00");
            }
            for (int numero = 1; numero <= MAXIMO_CORRELATIVO; numero++)
            {
                if (!usados.Contains(numero))
                {
                    return "C" + numero.ToString("00");
                }
            }
            throw new ExcepcionEstado(409, "No hay codigos disponibles: el rango C01..C99 esta completo.");
        }

        /// <summary>Registro nuevo: responde 409 si el codigo o el nombre ya existen.</summary>
        public Cargo Registrar(Cargo cargo)
        {
            Normalizar(cargo);
            if (repositorio.Existe(cargo.CodigoCargo))
            {
                throw new ExcepcionEstado(409, "Ya existe un cargo con el codigo " + cargo.CodigoCargo + ".");
            }
            ValidarNombreUnico(cargo);
            return Guardar(cargo);
        }

        /// <summary>Edicion: el codigo de la ruta manda sobre el del cuerpo.</summary>
        public Cargo Actualizar(string codigo, Cargo cargo)
        {
            string normalizado = NormalizarCodigo(codigo);
            Buscar(normalizado);
            cargo.CodigoCargo = normalizado;
            Normalizar(cargo);
            ValidarNombreUnico(cargo);
            return Guardar(cargo);
        }

        /// <summary>No se elimina un cargo con personal asignado: se sugiere marcarlo como inactivo.</summary>
        public override void Eliminar(string codigo)
        {
            string normalizado = NormalizarCodigo(codigo);
            Buscar(normalizado);
            int personal = personaRepositorio.ContarPorCargo(normalizado);
            if (personal > 0)
            {
                throw new ExcepcionEstado(409, "El cargo tiene " + personal
                    + " persona(s) asignada(s). Puede marcarlo como inactivo.");
            }
            base.Eliminar(normalizado);
        }

        /// <summary>
        /// Activa o inactiva varios cargos en una sola transaccion (un unico SaveChanges). Todos los codigos
        /// se validan antes de modificar nada: si alguno es invalido (400) o no existe (404) no se cambia ningun cargo.
        /// </summary>
        public List<Cargo> CambiarEstadoEnLote(List<string> codigos, bool activo)
        {
            if (codigos == null || codigos.Count == 0)
            {
                throw new ExcepcionEstado(400, "Seleccione al menos un cargo.");
            }
            var normalizados = new List<string>();
            foreach (string codigo in codigos)
            {
                string normalizado = NormalizarCodigo(codigo);
                if (!normalizados.Contains(normalizado))
                {
                    normalizados.Add(normalizado);
                }
            }
            List<Cargo> encontrados = repositorio.BuscarVarios(normalizados);
            if (encontrados.Count != normalizados.Count)
            {
                var existentes = new HashSet<string>(encontrados.Select(c => c.CodigoCargo));
                List<string> faltantes = normalizados.Where(c => !existentes.Contains(c)).ToList();
                throw new ExcepcionEstado(404, "No existe(n) el/los cargo(s): " + string.Join(", ", faltantes)
                    + ". No se modifico ningun cargo.");
            }
            foreach (Cargo cargo in encontrados)
            {
                cargo.Activo = activo;
            }
            repositorio.GuardarCambios();
            return encontrados.OrderBy(c => c.CodigoCargo, StringComparer.Ordinal).ToList();
        }

        /// <summary>Normaliza y valida codigo, nombre y estado del cargo (400 si incumple).</summary>
        public void Normalizar(Cargo cargo)
        {
            cargo.CodigoCargo = NormalizarCodigo(cargo.CodigoCargo);
            string nombre = ESPACIOS.Replace((cargo.Nombre ?? string.Empty).Trim(), " ");
            if (nombre.Length < 3 || nombre.Length > 100)
            {
                throw new ExcepcionEstado(400, "El nombre debe tener entre 3 y 100 caracteres.");
            }
            if (DIGITO.IsMatch(nombre))
            {
                throw new ExcepcionEstado(400, "El nombre del cargo no debe contener numeros.");
            }
            cargo.Nombre = nombre;
            if (!cargo.Activo.HasValue)
            {
                throw new ExcepcionEstado(400, "El estado del cargo es obligatorio.");
            }
        }

        private static string NormalizarCodigo(string codigo)
        {
            string normalizado = (codigo ?? string.Empty).Trim().ToUpperInvariant();
            if (!CODIGO.IsMatch(normalizado))
            {
                throw new ExcepcionEstado(400, "El codigo debe tener 3 letras o numeros, por ejemplo C08.");
            }
            return normalizado;
        }

        private void ValidarNombreUnico(Cargo cargo)
        {
            if (repositorio.ExisteNombre(cargo.Nombre, cargo.CodigoCargo))
            {
                throw new ExcepcionEstado(409, "Ya existe un cargo con ese nombre.");
            }
        }
    }
}
