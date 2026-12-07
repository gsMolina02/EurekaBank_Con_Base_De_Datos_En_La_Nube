using System.Collections.Generic;
using System.Linq;

namespace WS_EuBank_SOAPDOTNET_GR08.Mashup
{
    /// <summary>
    /// Identifica al actor del MASHUP a partir del usuario que inició sesión en el portal (tabla Usuario):
    /// - Cliente: la persona de Cliente con los mismos nombres y apellidos que el empleado del usuario.
    /// - Administrador: permiso ACTIVO sobre el módulo 2 ("Tablas"); registra comercios y genera los QR.
    /// Misma regla que el MASHUP Java y que TG.2.4.
    /// </summary>
    public class PerfilService
    {
        private readonly MashupContext _db;

        public PerfilService(MashupContext db)
        {
            _db = db;
        }

        public class Perfil
        {
            public string Usuario { get; set; }
            public string IdEmpleado { get; set; }
            public bool EsAdministrador { get; set; }
            public BancoCliente Cliente { get; set; }
        }

        public Perfil Obtener(string usuario)
        {
            string u = (usuario ?? "").Trim();
            if (u.Length == 0)
                throw new AccesoDenegadoException("Usuario no autenticado.");

            var registro = _db.Usuarios.AsNoTracking()
                .FirstOrDefault(x => x.Nombre == u && x.Estado == "ACTIVO");
            if (registro == null)
                throw new AccesoDenegadoException("Usuario no autenticado.");

            bool admin = _db.Permisos.AsNoTracking().Any(p =>
                p.IdEmpleado == registro.IdEmpleado && p.Modulo == BancoPermiso.ModuloTablas && p.Estado == "ACTIVO");

            BancoCliente cliente = null;
            var e = _db.Empleados.AsNoTracking().FirstOrDefault(x => x.IdEmpleado == registro.IdEmpleado);
            if (e != null)
            {
                cliente = _db.Clientes.AsNoTracking()
                    .Where(c => c.Paterno == e.Paterno && c.Materno == e.Materno && c.Nombre == e.Nombre)
                    .OrderBy(c => c.IdCliente)
                    .FirstOrDefault();
            }

            return new Perfil { Usuario = registro.Nombre, IdEmpleado = registro.IdEmpleado, EsAdministrador = admin, Cliente = cliente };
        }

        /// <summary>RQ04: el cliente debe estar autenticado y tener cuentas en EurekaBank.</summary>
        public Perfil ExigirCliente(string usuario)
        {
            var p = Obtener(usuario);
            if (p.Cliente == null)
                throw new AccesoDenegadoException("El usuario no tiene cuentas de cliente en EurekaBank.");
            return p;
        }

        public Perfil ExigirAdministrador(string usuario)
        {
            var p = Obtener(usuario);
            if (!p.EsAdministrador)
                throw new AccesoDenegadoException("Operación reservada al Administrador.");
            return p;
        }

        public PerfilData ComoData(string usuario)
        {
            var p = Obtener(usuario);
            return new PerfilData
            {
                Usuario = p.Usuario,
                EsAdministrador = p.EsAdministrador,
                EsCliente = p.Cliente != null,
                IdCliente = p.Cliente != null ? p.Cliente.IdCliente : null,
                NombreCliente = p.Cliente != null ? p.Cliente.NombreCompleto : null
            };
        }

        /// <summary>Cuentas del cliente autenticado (para elegir la cuenta de origen y la conversión).</summary>
        public List<CuentaClienteData> CuentasCliente(string usuario)
        {
            var p = ExigirCliente(usuario);
            string idCliente = p.Cliente.IdCliente;
            return _db.Cuentas.AsNoTracking()
                .Where(c => c.IdCliente == idCliente)
                .OrderBy(c => c.IdCuenta)
                .ToList()
                .Select(c => new CuentaClienteData { Cuenta = c.IdCuenta, Saldo = c.Saldo, Moneda = "USD", Estado = c.Estado })
                .ToList();
        }
    }
}
