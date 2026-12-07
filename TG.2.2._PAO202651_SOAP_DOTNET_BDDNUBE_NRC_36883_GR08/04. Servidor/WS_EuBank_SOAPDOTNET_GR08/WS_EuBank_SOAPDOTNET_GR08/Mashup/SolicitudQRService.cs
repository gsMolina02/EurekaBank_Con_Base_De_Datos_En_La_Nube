using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace WS_EuBank_SOAPDOTNET_GR08.Mashup
{
    /// <summary>
    /// QR dinámico: el establecimiento (Administrador) crea una SolicitudPagoQR con token aleatorio,
    /// importe y vencimiento de 10 minutos. El cliente la resuelve al escanear el QR.
    /// </summary>
    public class SolicitudQRService
    {
        public const int MinutosVigencia = 10;
        public const decimal ImporteMaximo = 100000m;

        private readonly MashupContext _db;
        private readonly PerfilService _perfiles;

        public SolicitudQRService(MashupContext db, PerfilService perfiles)
        {
            _db = db;
            _perfiles = perfiles;
        }

        public static bool TokenValido(string token)
        {
            return token != null && Regex.IsMatch(token, "^[0-9A-Fa-f]{64}$");
        }

        /// <summary>32 bytes aleatorios criptográficamente seguros = 64 caracteres hexadecimales.</summary>
        private static string NuevoToken()
        {
            var bytes = new byte[32];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return BitConverter.ToString(bytes).Replace("-", "");
        }

        public SolicitudData Crear(string usuario, long idEstablecimiento, decimal importe, string descripcion)
        {
            var admin = _perfiles.ExigirAdministrador(usuario);

            if (importe <= 0)                                                       // RQ03
                throw new ReglaNegocioException("El importe debe ser mayor que cero.");
            if (importe > ImporteMaximo || decimal.Round(importe, 2) != importe)
                throw new ReglaNegocioException("Importe inválido (máximo 100.000,00 con dos decimales).");

            var establecimiento = _db.Establecimientos.AsNoTracking()
                .FirstOrDefault(e => e.IdEstablecimiento == idEstablecimiento && e.Estado == "ACTIVO");
            if (establecimiento == null)                                            // RQ01
                throw new ReglaNegocioException("Establecimiento no disponible o inactivo.");

            string desc = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
            if (desc != null && desc.Length > 100) desc = desc.Substring(0, 100);

            var ahora = DateTime.UtcNow;
            var solicitud = new SolicitudPagoQR
            {
                Token = NuevoToken(),
                IdEstablecimiento = establecimiento.IdEstablecimiento,
                Importe = importe,
                Moneda = "USD",
                Descripcion = desc,
                FechaCreacionUtc = ahora,
                FechaExpiracionUtc = ahora.AddMinutes(MinutosVigencia),
                Pagada = false,
                Estado = EstadoPagoQR.Pendiente,
                UsuarioCreacion = admin.Usuario
            };
            _db.SolicitudesPagoQR.Add(solicitud);
            _db.SaveChanges();
            return ComoData(solicitud, establecimiento.NombreComercial, null, ahora);
        }

        /// <summary>
        /// Resolver el QR escaneado: valida token, vigencia, estado y comercio (RQ01, RQ02, RQ04, RQ08, RQ12).
        /// Solo presenta la solicitud: nunca debita.
        /// </summary>
        public SolicitudData Resolver(string usuario, string token)
        {
            _perfiles.ExigirCliente(usuario);
            if (!TokenValido(token))
                throw new NoEncontradoException("Solicitud QR inexistente.");

            var solicitud = _db.SolicitudesPagoQR.FirstOrDefault(s => s.Token == token);
            if (solicitud == null)
                throw new NoEncontradoException("Solicitud QR inexistente.");
            var establecimiento = _db.Establecimientos.AsNoTracking()
                .FirstOrDefault(e => e.IdEstablecimiento == solicitud.IdEstablecimiento);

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
                    _db.SaveChanges();
                }
                throw new ReglaNegocioException("La solicitud QR ha expirado.");
            }
            return ComoData(solicitud, establecimiento.NombreComercial, null, ahora);
        }

        /// <summary>Solicitudes recientes (Administrador), con su estado vigente.</summary>
        public List<SolicitudData> Listar(string usuario)
        {
            _perfiles.ExigirAdministrador(usuario);
            var ahora = DateTime.UtcNow;
            var filas = (
                from s in _db.SolicitudesPagoQR.AsNoTracking()
                join e in _db.Establecimientos.AsNoTracking() on s.IdEstablecimiento equals e.IdEstablecimiento into es
                from e in es.DefaultIfEmpty()
                join p in _db.PagosQR.AsNoTracking() on s.IdPago equals (long?)p.IdPago into ps
                from p in ps.DefaultIfEmpty()
                orderby s.IdSolicitud descending
                select new { s, Nombre = e != null ? e.NombreComercial : "(establecimiento eliminado)", Ref = p != null ? (Guid?)p.Referencia : null })
                .Take(50)
                .ToList();
            return filas.Select(f => ComoData(f.s, f.Nombre, f.Ref, ahora)).ToList();
        }

        /// <summary>Cancela una solicitud pendiente antes del pago (estado CANCELADO).</summary>
        public SolicitudData Cancelar(string usuario, string token)
        {
            _perfiles.ExigirAdministrador(usuario);
            if (!TokenValido(token))
                throw new NoEncontradoException("Solicitud QR inexistente.");

            SolicitudPagoQR solicitud;
            using (var tx = _db.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                // Se bloquea la fila para no cancelar una solicitud que se está pagando en ese momento.
                solicitud = PagoQRService.BloquearSolicitud(_db, token);
                if (solicitud == null)
                    throw new NoEncontradoException("Solicitud QR inexistente.");

                if (solicitud.Pagada || solicitud.Estado != EstadoPagoQR.Pendiente)
                    throw new ReglaNegocioException("Solo se pueden cancelar solicitudes pendientes (estado actual: " + solicitud.Estado + ").");

                solicitud.Estado = EstadoPagoQR.Cancelado;
                _db.SaveChanges();
                tx.Commit();
            }

            long idEst = solicitud.IdEstablecimiento;
            string nombre = _db.Establecimientos.AsNoTracking()
                .Where(e => e.IdEstablecimiento == idEst)
                .Select(e => e.NombreComercial).FirstOrDefault() ?? "";
            return ComoData(solicitud, nombre, null, DateTime.UtcNow);
        }

        private static SolicitudData ComoData(SolicitudPagoQR s, string nombreComercial, Guid? referencia, DateTime ahoraUtc)
        {
            return new SolicitudData
            {
                Token = s.Token,
                IdEstablecimiento = s.IdEstablecimiento,
                NombreComercial = nombreComercial,
                Importe = s.Importe,
                Moneda = s.Moneda,
                Descripcion = s.Descripcion,
                FechaCreacionUtc = Fechas.Utc(s.FechaCreacionUtc),
                FechaExpiracionUtc = Fechas.Utc(s.FechaExpiracionUtc),
                Pagada = s.Pagada,
                Estado = s.EstadoVigente(ahoraUtc),
                ReferenciaPago = referencia.HasValue ? referencia.Value.ToString() : null
            };
        }
    }
}
