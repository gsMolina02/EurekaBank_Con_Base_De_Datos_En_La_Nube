using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WS_EuBank_RESTDOTNET_GR08.Data;
using WS_EuBank_RESTDOTNET_GR08.Models.Mashup;

namespace WS_EuBank_RESTDOTNET_GR08.Services.Mashup
{
    /// <summary>
    /// Servicio transaccional de pagos QR (taller, sección 23). Débito al cliente y crédito al
    /// establecimiento en una sola transacción SQL Server (READ COMMITTED) con bloqueo pesimista
    /// (SELECT ... WITH (UPDLOCK, ROWLOCK, HOLDLOCK)):
    /// 1. idempotencia, 2. bloquear la solicitud, 3. validar vigencia y estado, 4. validar comercio,
    /// 5. bloquear cuentas en orden ascendente, 6. validar propiedad, estado y saldo, 7. debitar y
    /// acreditar, 8. registrar movimientos 011/012, 9. registrar el pago, 10. marcar la solicitud
    /// pagada, 11. COMMIT. Cualquier error provoca ROLLBACK.
    /// </summary>
    public class PagoQRService
    {
        public const string TipoPagoSalida = "011";   // Pago QR - Salida (cliente)
        public const string TipoPagoIngreso = "012";  // Pago QR - Ingreso (comercio)

        private readonly EurekaBankContext _db;
        private readonly PerfilService _perfiles;
        private readonly ILogger<PagoQRService> _logger;

        public PagoQRService(EurekaBankContext db, PerfilService perfiles, ILogger<PagoQRService> logger)
        {
            _db = db;
            _perfiles = perfiles;
            _logger = logger;
        }

        /// <returns>Referencia única del pago (la misma si se reenvía la misma clave de idempotencia).</returns>
        public async Task<Guid> PagarAsync(PagarRequest r)
        {
            string token = (r.Token ?? "").Trim();
            string cuentaOrigen = (r.CuentaOrigen ?? "").Trim();
            string clave = (r.IdempotencyKey ?? "").Trim();

            if (!SolicitudQRService.TokenValido(token))
                throw new ReglaNegocioException("Token inválido.");
            if (clave.Length == 0 || clave.Length > 100)
                throw new ReglaNegocioException("Se requiere una clave de idempotencia.");
            if (cuentaOrigen.Length == 0)
                throw new ReglaNegocioException("Debe seleccionar la cuenta de origen.");

            var perfil = await _perfiles.ExigirClienteAsync(r.Usuario);              // RQ04
            string idCliente = perfil.Cliente!.IdCliente;

            // Reintento de una operación ya procesada: se devuelve el mismo comprobante (sin segundo débito).
            var previo = await BuscarPorClaveAsync(clave);
            if (previo != null)
                return ValidarReintento(previo, idCliente);

            try
            {
                return await EjecutarPagoAsync(perfil, token, cuentaOrigen, clave);
            }
            catch (DbUpdateException ex) when (EsDuplicado(ex))
            {
                // Dos envíos simultáneos con la misma clave: la restricción UNIQUE de SQL Server decide.
                _db.ChangeTracker.Clear();
                var existente = await BuscarPorClaveAsync(clave);
                if (existente != null)
                    return ValidarReintento(existente, idCliente);
                throw new ReglaNegocioException("Esta solicitud ya fue pagada.");
            }
        }

        private async Task<Guid> EjecutarPagoAsync(PerfilService.Perfil perfil, string token, string cuentaOrigen, string clave)
        {
            string idCliente = perfil.Cliente!.IdCliente;

            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            try
            {
                // Bloqueo de la solicitud: dos pagos simultáneos del mismo QR se ejecutan uno detrás del otro.
                var solicitud = await BloquearSolicitudAsync(_db, token)
                    ?? throw new NoEncontradoException("Solicitud QR inexistente.");                      // RQ02

                if (solicitud.Pagada || solicitud.Estado == EstadoPagoQR.Confirmado)                   // RQ08
                {
                    var pagoAnterior = await _db.PagosQR.AsNoTracking()
                        .FirstOrDefaultAsync(p => p.IdSolicitud == solicitud.IdSolicitud);
                    if (pagoAnterior != null && pagoAnterior.IdempotencyKey == clave)
                        return ValidarReintento(pagoAnterior, idCliente);
                    throw new ReglaNegocioException("Esta solicitud ya fue pagada.");
                }
                if (solicitud.Estado == EstadoPagoQR.Cancelado)
                    throw new ReglaNegocioException("La solicitud fue cancelada por el establecimiento.");
                if (solicitud.Estado == EstadoPagoQR.Expirado || solicitud.Vencida(DateTime.UtcNow))   // RQ12
                    throw new ReglaNegocioException("La solicitud QR ha expirado.");
                if (solicitud.Importe <= 0)                                                            // RQ03
                    throw new ReglaNegocioException("El importe debe ser mayor que cero.");

                var establecimiento = await _db.Establecimientos.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.IdEstablecimiento == solicitud.IdEstablecimiento);
                if (establecimiento == null || !establecimiento.Activo)                                // RQ01
                    throw new ReglaNegocioException("El establecimiento no está activo.");

                string cuentaDestino = establecimiento.IdCuentaReceptora;
                if (cuentaOrigen == cuentaDestino)
                    throw new ReglaNegocioException("Las cuentas no pueden ser iguales.");

                // Bloqueo de ambas cuentas en orden ascendente (evita interbloqueos entre pagos cruzados):
                // una sentencia por cuenta, para que el orden de adquisición de los bloqueos sea explícito.
                var cuentas = new List<Cuenta>();
                foreach (var id in new[] { cuentaOrigen, cuentaDestino }.OrderBy(c => c, StringComparer.Ordinal))
                {
                    var bloqueada = (await _db.Cuentas
                            .FromSqlRaw("SELECT * FROM Cuenta WITH (UPDLOCK, ROWLOCK, HOLDLOCK) WHERE chr_cuencodigo = @cuenta",
                                ParametroChar("@cuenta", id, 8))
                            .ToListAsync())
                        .FirstOrDefault();
                    if (bloqueada != null) cuentas.Add(bloqueada);
                }
                var origen = cuentas.FirstOrDefault(c => c.IdCuenta == cuentaOrigen);
                var destino = cuentas.FirstOrDefault(c => c.IdCuenta == cuentaDestino);

                if (origen == null || origen.IdCliente != idCliente)                                    // RQ05
                    throw new AccesoDenegadoException("Cuenta de origen no autorizada.");
                if (destino == null)
                    throw new ReglaNegocioException("Cuenta receptora no disponible.");
                if (!origen.Activa)                                                                     // RQ06
                    throw new ReglaNegocioException("La cuenta de origen no está activa.");
                if (!destino.Activa)
                    throw new ReglaNegocioException("La cuenta receptora no está activa.");

                // El importe es SIEMPRE el registrado en la solicitud (nunca el enviado por el navegador).
                decimal importe = solicitud.Importe;
                int nroOrigen = origen.Debitar(importe);                                                // RQ07
                int nroDestino = destino.Acreditar(importe);

                var hoy = DateTime.Now.Date;
                _db.Movimientos.Add(new Movimiento                                                      // RQ09
                {
                    IdCuenta = origen.IdCuenta, Numero = nroOrigen, Fecha = hoy, IdEmpleado = perfil.IdEmpleado,
                    Tipo = TipoPagoSalida, Importe = importe, CuentaReferencia = destino.IdCuenta
                });
                _db.Movimientos.Add(new Movimiento
                {
                    IdCuenta = destino.IdCuenta, Numero = nroDestino, Fecha = hoy, IdEmpleado = perfil.IdEmpleado,
                    Tipo = TipoPagoIngreso, Importe = importe, CuentaReferencia = origen.IdCuenta
                });
                await _db.SaveChangesAsync();

                var pago = new PagoQR                                                                    // RQ10
                {
                    Referencia = Guid.NewGuid(),
                    IdSolicitud = solicitud.IdSolicitud,
                    IdCliente = idCliente,
                    IdCuentaOrigen = origen.IdCuenta,
                    IdCuentaDestino = destino.IdCuenta,
                    Importe = importe,
                    Moneda = solicitud.Moneda,
                    FechaPagoUtc = DateTime.UtcNow,
                    Estado = EstadoPagoQR.Confirmado,
                    IdempotencyKey = clave
                };
                _db.PagosQR.Add(pago);
                await _db.SaveChangesAsync();

                solicitud.Pagada = true;
                solicitud.IdPago = pago.IdPago;
                solicitud.Estado = EstadoPagoQR.Confirmado;
                await _db.SaveChangesAsync();

                await tx.CommitAsync();
                _logger.LogInformation("Pago QR {Referencia} confirmado: {Origen} -> {Destino} USD {Importe}",
                    pago.Referencia, origen.IdCuenta, destino.IdCuenta, importe);
                return pago.Referencia;
            }
            catch
            {
                try { await tx.RollbackAsync(); } catch { /* la conexión pudo haberse perdido: SQL Server revierte */ }
                _db.ChangeTracker.Clear();
                throw;
            }
        }

        /// <summary>Comprobante: solo el cliente que pagó (o el Administrador) puede consultarlo.</summary>
        public async Task<ComprobanteDto> ComprobanteAsync(string? usuario, string? referencia)
        {
            var perfil = await _perfiles.ObtenerAsync(usuario);
            if (!Guid.TryParse(referencia, out var guid))
                throw new NoEncontradoException("El comprobante no existe.");

            var pago = await _db.PagosQR.AsNoTracking().Include(p => p.Solicitud)
                .FirstOrDefaultAsync(p => p.Referencia == guid)
                ?? throw new NoEncontradoException("El comprobante no existe.");

            if (!perfil.EsAdministrador && (perfil.Cliente == null || perfil.Cliente.IdCliente != pago.IdCliente))
                throw new AccesoDenegadoException("El comprobante no pertenece al usuario.");

            return (await ComoComprobantesAsync(new List<PagoQR> { pago })).First();
        }

        /// <summary>Historial de pagos QR del cliente (opcionalmente de una de sus cuentas).</summary>
        public async Task<List<ComprobanteDto>> HistorialAsync(string? usuario, string? cuenta)
        {
            var perfil = await _perfiles.ExigirClienteAsync(usuario);
            string idCliente = perfil.Cliente!.IdCliente;
            var consulta = _db.PagosQR.AsNoTracking().Include(p => p.Solicitud).Where(p => p.IdCliente == idCliente);

            if (!string.IsNullOrWhiteSpace(cuenta))
            {
                string c = cuenta.Trim();
                bool propia = await _db.Cuentas.AnyAsync(x => x.IdCuenta == c && x.IdCliente == idCliente);
                if (!propia)
                    throw new AccesoDenegadoException("La cuenta no pertenece al cliente.");
                consulta = consulta.Where(p => p.IdCuentaOrigen == c);
            }

            var pagos = await consulta.OrderByDescending(p => p.FechaPagoUtc).ToListAsync();
            return await ComoComprobantesAsync(pagos);
        }

        private async Task<List<ComprobanteDto>> ComoComprobantesAsync(List<PagoQR> pagos)
        {
            var idsEst = pagos.Where(p => p.Solicitud != null).Select(p => p.Solicitud!.IdEstablecimiento).Distinct().ToList();
            var establecimientos = await _db.Establecimientos.AsNoTracking()
                .Where(e => idsEst.Contains(e.IdEstablecimiento)).ToDictionaryAsync(e => e.IdEstablecimiento);
            var idsCli = pagos.Select(p => p.IdCliente).Distinct().ToList();
            var clientes = await _db.Clientes.AsNoTracking()
                .Where(c => idsCli.Contains(c.IdCliente)).ToDictionaryAsync(c => c.IdCliente);

            return pagos.Select(p =>
            {
                Establecimiento? e = null;
                if (p.Solicitud != null) establecimientos.TryGetValue(p.Solicitud.IdEstablecimiento, out e);
                clientes.TryGetValue(p.IdCliente, out var cli);
                return new ComprobanteDto
                {
                    Referencia = p.Referencia,
                    Estado = p.Estado,
                    Importe = p.Importe,
                    Moneda = p.Moneda,
                    FechaPagoUtc = p.FechaPagoUtc,
                    CuentaOrigen = p.IdCuentaOrigen,
                    CuentaDestino = p.IdCuentaDestino,
                    Cliente = cli?.NombreCompleto ?? p.IdCliente,
                    NombreComercial = e?.NombreComercial ?? "(establecimiento no disponible)",
                    IdentificacionTributaria = e?.IdentificacionTributaria ?? "",
                    Descripcion = p.Solicitud?.Descripcion
                };
            }).ToList();
        }

        private Task<PagoQR?> BuscarPorClaveAsync(string clave) =>
            _db.PagosQR.AsNoTracking().FirstOrDefaultAsync(p => p.IdempotencyKey == clave);

        private static Guid ValidarReintento(PagoQR pago, string idCliente)
        {
            if (pago.IdCliente != idCliente)
                throw new AccesoDenegadoException("La clave de idempotencia pertenece a otra operación.");
            return pago.Referencia;
        }

        /// <summary>Violación de UNIQUE en SQL Server: 2627 (restricción UNIQUE/PK) o 2601 (índice único).</summary>
        private static bool EsDuplicado(Exception ex)
        {
            for (Exception? e = ex; e != null; e = e.InnerException)
            {
                if (e is SqlException sql && (sql.Number == 2627 || sql.Number == 2601))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Lee y bloquea la solicitud hasta el COMMIT/ROLLBACK (UPDLOCK: otro pago del mismo QR espera;
        /// HOLDLOCK: mantiene el bloqueo dentro de READ COMMITTED). Debe llamarse dentro de una transacción.
        /// </summary>
        internal static async Task<SolicitudPagoQR?> BloquearSolicitudAsync(EurekaBankContext db, string token) =>
            (await db.SolicitudesPagoQR
                .FromSqlRaw("SELECT * FROM solicitudes_pago_qr WITH (UPDLOCK, ROWLOCK, HOLDLOCK) WHERE token = @token",
                    ParametroChar("@token", token, 64))
                .ToListAsync())
            .FirstOrDefault();

        /// <summary>Parámetro CHAR (no NVARCHAR) para comparar con columnas CHAR sin conversión implícita.</summary>
        private static SqlParameter ParametroChar(string nombre, string valor, int longitud) =>
            new SqlParameter(nombre, SqlDbType.Char, longitud) { Value = valor };
    }
}
