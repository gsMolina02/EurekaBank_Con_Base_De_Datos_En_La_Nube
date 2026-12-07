using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace WS_EuBank_SOAPDOTNET_GR08.Mashup
{
    /// <summary>Registro y administración de establecimientos comerciales (solo Administrador).</summary>
    public class EstablecimientoService
    {
        private readonly MashupContext _db;
        private readonly PerfilService _perfiles;

        public EstablecimientoService(MashupContext db, PerfilService perfiles)
        {
            _db = db;
            _perfiles = perfiles;
        }

        public static EstablecimientoData ComoData(Establecimiento e)
        {
            return new EstablecimientoData
            {
                IdEstablecimiento = e.IdEstablecimiento,
                NombreComercial = e.NombreComercial,
                IdentificacionTributaria = e.IdentificacionTributaria,
                Direccion = e.Direccion,
                Telefono = e.Telefono,
                Correo = e.Correo,
                IdCuentaReceptora = e.IdCuentaReceptora,
                Activo = e.Activo
            };
        }

        public List<EstablecimientoData> Listar(string usuario, bool soloActivos)
        {
            _perfiles.ExigirAdministrador(usuario);
            IQueryable<Establecimiento> consulta = _db.Establecimientos.AsNoTracking();
            if (soloActivos)
                consulta = consulta.Where(e => e.Estado == "ACTIVO");
            return consulta.OrderBy(e => e.IdEstablecimiento).ToList().Select(ComoData).ToList();
        }

        public EstablecimientoData Registrar(string usuario, EstablecimientoData r)
        {
            _perfiles.ExigirAdministrador(usuario);
            if (r == null)
                throw new ReglaNegocioException("Datos del establecimiento incompletos.");

            string nombre = (r.NombreComercial ?? "").Trim();
            string ruc = (r.IdentificacionTributaria ?? "").Trim();
            string cuenta = (r.IdCuentaReceptora ?? "").Trim();
            string correo = string.IsNullOrWhiteSpace(r.Correo) ? null : r.Correo.Trim();

            if (nombre.Length == 0 || nombre.Length > 120)
                throw new ReglaNegocioException("El nombre comercial es obligatorio (máximo 120 caracteres).");
            if (!Regex.IsMatch(ruc, "^[0-9]{13}$"))
                throw new ReglaNegocioException("La identificación tributaria (RUC) debe tener 13 dígitos.");
            if (correo != null && !Regex.IsMatch(correo, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                throw new ReglaNegocioException("El correo no es válido.");

            var cuentaReceptora = _db.Cuentas.AsNoTracking().FirstOrDefault(c => c.IdCuenta == cuenta);
            if (cuentaReceptora == null || !cuentaReceptora.Activa)
                throw new ReglaNegocioException("La cuenta receptora no existe o no está activa.");
            if (_db.Establecimientos.Any(e => e.IdentificacionTributaria == ruc))
                throw new ReglaNegocioException("Ya existe un establecimiento con esa identificación tributaria.");
            if (_db.Establecimientos.Any(e => e.IdCuentaReceptora == cuenta))
                throw new ReglaNegocioException("La cuenta receptora ya pertenece a otro establecimiento.");

            var nuevo = new Establecimiento
            {
                NombreComercial = nombre,
                IdentificacionTributaria = ruc,
                Direccion = Limitar(r.Direccion, 200),
                Telefono = Limitar(r.Telefono, 20),
                Correo = correo,
                IdCuentaReceptora = cuenta,
                Activo = true
            };
            _db.Establecimientos.Add(nuevo);
            _db.SaveChanges();
            return ComoData(nuevo);
        }

        /// <summary>Activa o desactiva un comercio (RQ01: un comercio inactivo no puede cobrar).</summary>
        public EstablecimientoData CambiarEstado(string usuario, long id, bool activo)
        {
            _perfiles.ExigirAdministrador(usuario);
            var e = _db.Establecimientos.FirstOrDefault(x => x.IdEstablecimiento == id);
            if (e == null)
                throw new NoEncontradoException("El establecimiento no existe.");
            e.Activo = activo;
            _db.SaveChanges();
            return ComoData(e);
        }

        private static string Limitar(string valor, int max)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;
            string v = valor.Trim();
            return v.Length > max ? v.Substring(0, max) : v;
        }
    }
}
