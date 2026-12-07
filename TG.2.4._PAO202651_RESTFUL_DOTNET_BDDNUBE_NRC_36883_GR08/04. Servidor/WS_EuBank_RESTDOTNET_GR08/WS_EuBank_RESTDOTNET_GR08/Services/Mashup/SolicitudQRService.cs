using System.Data;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WS_EuBank_RESTDOTNET_GR08.Data;
using WS_EuBank_RESTDOTNET_GR08.Models.Mashup;

namespace WS_EuBank_RESTDOTNET_GR08.Services.Mashup
{
    /// <summary>
    /// QR dinámico: el establecimiento (Administrador) crea una SolicitudPagoQR con token aleatorio,
    /// importe y vencimiento de 10 minutos. El cliente la resuelve al escanear el QR.
    /// </summary>
    public class SolicitudQRService
    {
        public const int MinutosVigencia = 10;
        public const decimal ImporteMaximo = 100000m;

        private readonly EurekaBankContext _db;
        private readonly PerfilService _perfiles;

        public SolicitudQRService(EurekaBankContext db, PerfilService perfiles)
        {
            _db = db;
            _perfiles = perfiles;
        }

        public static bool TokenValido(string? token) =>
            token != null && Regex.IsMatch(token, "^[0-9A-Fa-f]{64}$");

        public async Task<SolicitudDto> CrearAsync(CrearSolicitudRequest r)
        {
            var admin = await _perfiles.ExigirAdministradorAsync(r.Usuario);

            if (r.Importe <= 0)                                                   // RQ03
                throw new ReglaNegocioException("El importe debe ser mayor que cero.");
            if (r.Importe > ImporteMaximo || decimal.Round(r.Importe, 2) != r.Importe)
                throw new ReglaNegocioException("Importe inválido (máximo 100.000,00 con dos decimales).");

            var establecimiento = await _db.Establecimientos.AsNoTracking()
                .FirstOrDefaultAsync(e => e.IdEstablecimiento == r.IdEstablecimiento && e.Estado == "ACTIVO");
            if (establecimiento == null)                                          // RQ01
                throw new ReglaNegocioException("Establecimiento no disponible o inactivo.");

            var ahora = DateTime.UtcNow;
            var solicitud = new SolicitudPagoQR
            {
                // 32 bytes aleatorios criptográficamente seguros = 64 caracteres hexadecimales
                Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
                IdEstablecimiento = establecimiento.IdEstablecimiento,
                Importe = r.Importe,
                Moneda = "USD",
                Descripcion = string.IsNullOrWhiteSpace(r.Descripcion) ? null : r.Descripcion.Trim()[..Math.Min(100, r.Descripcion.Trim().Length)],
                FechaCreacionUtc = ahora,
                FechaExpiracionUtc = ahora.AddMinutes(MinutosVigencia),
                Pagada = false,
                Estado = EstadoPagoQR.Pendiente,
                UsuarioCreacion = admin.Usuario
            };
            _db.SolicitudesPagoQR.Add(solicitud);
            await _db.SaveChangesAsync();
            return ComoDto(solicitud, establecimiento.NombreComercial, null, ahora);
        }

        /// <summary>
        /// Resolver el QR escaneado: valida token, vigencia, estado y comercio (RQ01, RQ02, RQ04, RQ08, RQ12).
        /// Solo presenta la solicitud: nunca debita.
        /// </summary>
        public async Task<SolicitudDto> ResolverAsync(string? usuario, string? token)
        {
            await _perfiles.ExigirClienteAsync(usuario);
            if (!TokenValido(token))
                throw new NoEncontradoException("Solicitud QR inexistente.");

            var solicitud = await _db.SolicitudesPagoQR.FirstOrDefaultAsync(s => s.Token == token)
                ?? throw new NoEncontradoException("Solicitud QR inexistente.");
            var establecimiento = await _db.Establecimientos.AsNoTracking()
                .FirstOrDefaultAsync(e => e.IdEstablecimiento == solicitud.IdEstablecimiento);

            var ahora = DateTime.UtcNow;
            if (establecimiento == null || !establecimiento.Activo)
                throw new ReglaNegocioException("El establecimiento no está activo.");
            if (solicitud.Pagada || solicitud.Estado == EstadoPagoQR.Confirmado)
                throw new ReglaNegocioException("Esta solicitud ya fue pagada.");
            if (solicitud.Estado == EstadoPagoQR.Cancelado)
                throw new ReglaNegocioException("La solicitud fue cancelada por el establecimiento.");
            if (solicitud.Vencida(ahora))
            {
                if (solicitud.Estado == EstadoPagoQR.Pendiente)
                {
                    solicitud.Estado = EstadoPagoQR.Expirado;
                    await _db.SaveChangesAsync();
                }
                throw new ReglaNegocioException("La solicitud QR ha expirado.");
            }
            return ComoDto(solicitud, establecimiento.NombreComercial, null, ahora);
        }

        /// <summary>Solicitudes recientes (Administrador), con su estado vigente.</summary>
        public async Task<List<SolicitudDto>> ListarAsync(string? usuario)
        {
            await _perfiles.ExigirAdministradorAsync(usuario);
            var ahora = DateTime.UtcNow;
            var filas = await (
                from s in _db.SolicitudesPagoQR.AsNoTracking()
                join e in _db.Establecimientos.AsNoTracking() on s.IdEstablecimiento equals e.IdEstablecimiento into es
                from e in es.DefaultIfEmpty()
                join p in _db.PagosQR.AsNoTracking() on s.IdPago equals (long?)p.IdPago into ps
                from p in ps.DefaultIfEmpty()
                orderby s.IdSolicitud descending
                select new { s, Nombre = e != null ? e.NombreComercial : "(establecimiento eliminado)", Ref = p != null ? (Guid?)p.Referencia : null })
                .Take(50)
                .ToListAsync();
            return filas.Select(f => ComoDto(f.s, f.Nombre, f.Ref, ahora)).ToList();
        }

        /// <summary>Cancela una solicitud pendiente antes del pago (estado CANCELADO).</summary>
        public async Task<SolicitudDto> CancelarAsync(string? usuario, string? token)
        {
            await _perfiles.ExigirAdministradorAsync(usuario);
            if (!TokenValido(token))
                throw new NoEncontradoException("Solicitud QR inexistente.");

            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            // Se bloquea la fila para no cancelar una solicitud que se está pagando en ese momento.
            var solicitud = await PagoQRService.BloquearSolicitudAsync(_db, token!)
                ?? throw new NoEncontradoException("Solicitud QR inexistente.");

            if (solicitud.Pagada || solicitud.Estado != EstadoPagoQR.Pendiente)
                throw new ReglaNegocioException($"Solo se pueden cancelar solicitudes pendientes (estado actual: {solicitud.Estado}).");

            solicitud.Estado = EstadoPagoQR.Cancelado;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var nombre = await _db.Establecimientos.AsNoTracking()
                .Where(e => e.IdEstablecimiento == solicitud.IdEstablecimiento)
                .Select(e => e.NombreComercial).FirstOrDefaultAsync() ?? "";
            return ComoDto(solicitud, nombre, null, DateTime.UtcNow);
        }

        private static SolicitudDto ComoDto(SolicitudPagoQR s, string nombreComercial, Guid? referencia, DateTime ahoraUtc) => new SolicitudDto
        {
            Token = s.Token,
            IdEstablecimiento = s.IdEstablecimiento,
            NombreComercial = nombreComercial,
            Importe = s.Importe,
            Moneda = s.Moneda,
            Descripcion = s.Descripcion,
            FechaCreacionUtc = s.FechaCreacionUtc,
            FechaExpiracionUtc = s.FechaExpiracionUtc,
            Pagada = s.Pagada,
            Estado = s.EstadoVigente(ahoraUtc),
            ReferenciaPago = referencia?.ToString()
        };
    }
}
