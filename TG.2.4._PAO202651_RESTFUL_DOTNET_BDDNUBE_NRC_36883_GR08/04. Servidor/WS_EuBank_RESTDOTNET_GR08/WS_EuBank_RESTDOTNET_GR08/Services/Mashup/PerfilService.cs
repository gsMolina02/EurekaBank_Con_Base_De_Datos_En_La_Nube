using Microsoft.EntityFrameworkCore;
using WS_EuBank_RESTDOTNET_GR08.Data;
using WS_EuBank_RESTDOTNET_GR08.Models.Mashup;

namespace WS_EuBank_RESTDOTNET_GR08.Services.Mashup
{
    /// <summary>
    /// Identifica al actor del MASHUP a partir del usuario que inició sesión en el portal (tabla Usuario):
    /// - Cliente: la persona de Cliente con los mismos nombres y apellidos que el empleado del usuario.
    /// - Administrador: permiso ACTIVO sobre el módulo 2 ("Tablas"); registra comercios y genera los QR.
    /// Misma regla que el MASHUP Java (PerfilService / UsuarioRepository).
    /// </summary>
    public class PerfilService
    {
        private readonly EurekaBankContext _db;

        public PerfilService(EurekaBankContext db)
        {
            _db = db;
        }

        public sealed record Perfil(string Usuario, string IdEmpleado, bool EsAdministrador, Cliente? Cliente);

        public async Task<Perfil> ObtenerAsync(string? usuario)
        {
            string u = (usuario ?? "").Trim();
            if (u.Length == 0)
                throw new AccesoDenegadoException("Usuario no autenticado.");

            var registro = await _db.Usuarios.AsNoTracking()
                .Include(x => x.Empleado)
                .FirstOrDefaultAsync(x => x.Nombre == u && x.Estado == "ACTIVO");
            if (registro == null)
                throw new AccesoDenegadoException("Usuario no autenticado.");

            bool admin = await _db.Permisos.AsNoTracking().AnyAsync(p =>
                p.IdEmpleado == registro.IdEmpleado && p.Modulo == Permiso.ModuloTablas && p.Estado == "ACTIVO");

            Cliente? cliente = null;
            var e = registro.Empleado;
            if (e != null)
            {
                cliente = await _db.Clientes.AsNoTracking()
                    .Where(c => c.Paterno == e.Paterno && c.Materno == e.Materno && c.Nombre == e.Nombre)
                    .OrderBy(c => c.IdCliente)
                    .FirstOrDefaultAsync();
            }

            return new Perfil(registro.Nombre, registro.IdEmpleado, admin, cliente);
        }

        /// <summary>RQ04: el cliente debe estar autenticado y tener cuentas en EurekaBank.</summary>
        public async Task<Perfil> ExigirClienteAsync(string? usuario)
        {
            var p = await ObtenerAsync(usuario);
            if (p.Cliente == null)
                throw new AccesoDenegadoException("El usuario no tiene cuentas de cliente en EurekaBank.");
            return p;
        }

        public async Task<Perfil> ExigirAdministradorAsync(string? usuario)
        {
            var p = await ObtenerAsync(usuario);
            if (!p.EsAdministrador)
                throw new AccesoDenegadoException("Operación reservada al Administrador.");
            return p;
        }

        public async Task<PerfilDto> ComoDtoAsync(string? usuario)
        {
            var p = await ObtenerAsync(usuario);
            return new PerfilDto
            {
                Usuario = p.Usuario,
                EsAdministrador = p.EsAdministrador,
                EsCliente = p.Cliente != null,
                IdCliente = p.Cliente?.IdCliente,
                NombreCliente = p.Cliente?.NombreCompleto
            };
        }

        /// <summary>Cuentas del cliente autenticado (para elegir la cuenta de origen y la conversión).</summary>
        public async Task<List<CuentaClienteDto>> CuentasClienteAsync(string? usuario)
        {
            var p = await ExigirClienteAsync(usuario);
            return await _db.Cuentas.AsNoTracking()
                .Where(c => c.IdCliente == p.Cliente!.IdCliente)
                .OrderBy(c => c.IdCuenta)
                .Select(c => new CuentaClienteDto
                {
                    Cuenta = c.IdCuenta,
                    Saldo = c.Saldo,
                    Moneda = "USD",
                    Estado = c.Estado
                })
                .ToListAsync();
        }
    }
}
