using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WS_EuBank_RESTDOTNET_GR08.Data;
using WS_EuBank_RESTDOTNET_GR08.Models.Mashup;

namespace WS_EuBank_RESTDOTNET_GR08.Services.Mashup
{
    /// <summary>Registro y administración de establecimientos comerciales (solo Administrador).</summary>
    public class EstablecimientoService
    {
        private readonly EurekaBankContext _db;
        private readonly PerfilService _perfiles;

        public EstablecimientoService(EurekaBankContext db, PerfilService perfiles)
        {
            _db = db;
            _perfiles = perfiles;
        }

        public static EstablecimientoDto ComoDto(Establecimiento e) => new EstablecimientoDto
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

        public async Task<List<EstablecimientoDto>> ListarAsync(string? usuario, bool soloActivos)
        {
            await _perfiles.ExigirAdministradorAsync(usuario);
            var consulta = _db.Establecimientos.AsNoTracking();
            if (soloActivos)
                consulta = consulta.Where(e => e.Estado == "ACTIVO");
            var lista = await consulta.OrderBy(e => e.IdEstablecimiento).ToListAsync();
            return lista.Select(ComoDto).ToList();
        }

        public async Task<EstablecimientoDto> RegistrarAsync(RegistrarEstablecimientoRequest r)
        {
            await _perfiles.ExigirAdministradorAsync(r.Usuario);

            string nombre = (r.NombreComercial ?? "").Trim();
            string ruc = (r.IdentificacionTributaria ?? "").Trim();
            string cuenta = (r.IdCuentaReceptora ?? "").Trim();
            string? correo = string.IsNullOrWhiteSpace(r.Correo) ? null : r.Correo.Trim();

            if (nombre.Length == 0 || nombre.Length > 120)
                throw new ReglaNegocioException("El nombre comercial es obligatorio (máximo 120 caracteres).");
            if (!Regex.IsMatch(ruc, "^[0-9]{13}$"))
                throw new ReglaNegocioException("La identificación tributaria (RUC) debe tener 13 dígitos.");
            if (correo != null && !Regex.IsMatch(correo, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                throw new ReglaNegocioException("El correo no es válido.");

            var cuentaReceptora = await _db.Cuentas.AsNoTracking().FirstOrDefaultAsync(c => c.IdCuenta == cuenta);
            if (cuentaReceptora == null || !cuentaReceptora.Activa)
                throw new ReglaNegocioException("La cuenta receptora no existe o no está activa.");
            if (await _db.Establecimientos.AnyAsync(e => e.IdentificacionTributaria == ruc))
                throw new ReglaNegocioException("Ya existe un establecimiento con esa identificación tributaria.");
            if (await _db.Establecimientos.AnyAsync(e => e.IdCuentaReceptora == cuenta))
                throw new ReglaNegocioException("La cuenta receptora ya pertenece a otro establecimiento.");

            var e = new Establecimiento
            {
                NombreComercial = nombre,
                IdentificacionTributaria = ruc,
                Direccion = Limitar(r.Direccion, 200),
                Telefono = Limitar(r.Telefono, 20),
                Correo = correo,
                IdCuentaReceptora = cuenta,
                Activo = true
            };
            _db.Establecimientos.Add(e);
            await _db.SaveChangesAsync();
            return ComoDto(e);
        }

        /// <summary>Activa o desactiva un comercio (RQ01: un comercio inactivo no puede cobrar).</summary>
        public async Task<EstablecimientoDto> CambiarEstadoAsync(long id, CambiarEstadoRequest r)
        {
            await _perfiles.ExigirAdministradorAsync(r.Usuario);
            var e = await _db.Establecimientos.FirstOrDefaultAsync(x => x.IdEstablecimiento == id)
                ?? throw new NoEncontradoException("El establecimiento no existe.");
            e.Activo = r.Activo;
            await _db.SaveChangesAsync();
            return ComoDto(e);
        }

        private static string? Limitar(string? valor, int max)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;
            string v = valor.Trim();
            return v.Length > max ? v.Substring(0, max) : v;
        }
    }
}
