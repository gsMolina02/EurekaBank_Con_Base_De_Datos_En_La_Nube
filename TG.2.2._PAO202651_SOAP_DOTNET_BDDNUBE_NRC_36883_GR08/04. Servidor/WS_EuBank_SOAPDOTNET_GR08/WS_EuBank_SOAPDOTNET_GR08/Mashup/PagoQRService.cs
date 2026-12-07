using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;

namespace WS_EuBank_SOAPDOTNET_GR08.Mashup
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

        private readonly MashupContext _db;
        private readonly PerfilService _perfiles;

        public PagoQRService(MashupContext db, PerfilService perfiles)
        {
            _db = db;
            _perfiles = perfiles;
        }

        /// <returns>Referencia única del pago (la misma si se reenvía la misma clave de idempotencia).</returns>
        public Guid Pagar(string usuario, string tokenRecibido, string cuentaRecibida, string claveRecibida)
        {
            string token = (tokenRecibido ?? "").Trim();
            string cuentaOrigen = (cuentaRecibida ?? "").Trim();
            string clave = (claveRecibida ?? "").Trim();

            if (!SolicitudQRService.TokenValido(token))
                throw new ReglaNegocioException("Token inválido.");
            if (clave.Length == 0 || clave.Length > 100)
                throw new ReglaNegocioException("Se requiere una clave de idempotencia.");
            if (cuentaOrigen.Length == 0)
                throw new ReglaNegocioException("Debe seleccionar la cuenta de origen.");

            var perfil = _perfiles.ExigirCliente(usuario);                              // RQ04
            string idCliente = perfil.Cliente.IdCliente;

            // Reintento de una operación ya procesada: se devuelve el mismo comprobante (sin segundo débito).
            var previo = BuscarPorClave(_db, clave);
            if (previo != null)
                return ValidarReintento(previo, idCliente);

            try
            {
                return EjecutarPago(perfil, token, cuentaOrigen, clave);
            }
            catch (DbUpdateException ex)
            {
                if (!EsDuplicado(ex)) throw;
                // Dos envíos simultáneos con la misma clave: la restricción UNIQUE de SQL Server decide.
                using (var nuevo = new MashupContext())
                {
                    var existente = BuscarPorClave(nuevo, clave);
                    if (existente != null)
                        return ValidarReintento(existente, idCliente);
                }
                throw new ReglaNegocioException("Esta solicitud ya fue pagada.");
            }
        }

        private Guid EjecutarPago(PerfilService.Perfil perfil, string token, string cuentaOrigen, string clave)
        {
            string idCliente = perfil.Cliente.IdCliente;

            using (var tx = _db.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    // Bloqueo de la solicitud: dos pagos simultáneos del mismo QR se ejecutan uno detrás del otro.
                    // (EF6: DbSet.SqlQuery no respeta [Column]; se bloquea la fila por SQL y luego se lee con LINQ.)
                    var solicitud = BloquearSolicitud(_db, token);
                    if (solicitud == null)
                        throw new NoEncontradoException("Solicitud QR inexistente.");                      // RQ02

                    if (solicitud.Pagada || solicitud.Estado == EstadoPagoQR.Confirmado)                   // RQ08
                    {
                        long idSol = solicitud.IdSolicitud;
                        var pagoAnterior = _db.PagosQR.AsNoTracking().FirstOrDefault(p => p.IdSolicitud == idSol);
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

                    long idEst = solicitud.IdEstablecimiento;
                    var establecimiento = _db.Establecimientos.AsNoTracking().FirstOrDefault(e => e.IdEstablecimiento == idEst);
                    if (establecimiento == null || !establecimiento.Activo)                                // RQ01
                        throw new ReglaNegocioException("El establecimiento no está activo.");

                    string cuentaDestino = establecimiento.IdCuentaReceptora;
                    if (cuentaOrigen == cuentaDestino)
                        throw new ReglaNegocioException("Las cuentas no pueden ser iguales.");

                    // Bloqueo de ambas cuentas en orden ascendente (evita interbloqueos entre pagos cruzados):
                    // una sentencia por cuenta, para que el orden de adquisición de los bloqueos sea explícito.
                    foreach (string id in new[] { cuentaOrigen, cuentaDestino }.OrderBy(c => c, StringComparer.Ordinal))
                    {
                        _db.Database
                            .SqlQuery<string>("SELECT chr_cuencodigo FROM Cuenta WITH (UPDLOCK, ROWLOCK, HOLDLOCK) WHERE chr_cuencodigo = @cuenta",
                                ParametroChar("@cuenta", id, 8))
                            .ToList();
                    }
                    var cuentas = _db.Cuentas
                        .Where(c => c.IdCuenta == cuentaOrigen || c.IdCuenta == cuentaDestino)
                        .ToList();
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
                    _db.Movimientos.Add(new BancoMovimiento                                                 // RQ09
                    {
                        IdCuenta = origen.IdCuenta, Numero = nroOrigen, Fecha = hoy, IdEmpleado = perfil.IdEmpleado,
                        Tipo = TipoPagoSalida, Importe = importe, CuentaReferencia = destino.IdCuenta
                    });
                    _db.Movimientos.Add(new BancoMovimiento
                    {
                        IdCuenta = destino.IdCuenta, Numero = nroDestino, Fecha = hoy, IdEmpleado = perfil.IdEmpleado,
                        Tipo = TipoPagoIngreso, Importe = importe, CuentaReferencia = origen.IdCuenta
                    });
                    _db.SaveChanges();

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
                    _db.SaveChanges();

                    solicitud.Pagada = true;
                    solicitud.IdPago = pago.IdPago;
                    solicitud.Estado = EstadoPagoQR.Confirmado;
                    _db.SaveChanges();

                    tx.Commit();
                    Trace.TraceInformation("Pago QR {0} confirmado: {1} -> {2} USD {3}",
                        pago.Referencia, origen.IdCuenta, destino.IdCuenta, importe);
                    return pago.Referencia;
                }
                catch
                {
                    try { tx.Rollback(); } catch { /* la conexión pudo haberse perdido: SQL Server revierte */ }
                    throw;
                }
            }
        }

        /// <summary>Comprobante: solo el cliente que pagó (o el Administrador) puede consultarlo.</summary>
        public ComprobanteData Comprobante(string usuario, string referencia)
        {
            var perfil = _perfiles.Obtener(usuario);
            Guid guid;
            if (!Guid.TryParse(referencia, out guid))
                throw new NoEncontradoException("El comprobante no existe.");

            var pago = _db.PagosQR.AsNoTracking().Include(p => p.Solicitud).FirstOrDefault(p => p.Referencia == guid);
            if (pago == null)
                throw new NoEncontradoException("El comprobante no existe.");

            if (!perfil.EsAdministrador && (perfil.Cliente == null || perfil.Cliente.IdCliente != pago.IdCliente))
                throw new AccesoDenegadoException("El comprobante no pertenece al usuario.");

            return ComoComprobantes(new List<PagoQR> { pago }).First();
        }

        /// <summary>Historial de pagos QR del cliente (opcionalmente de una de sus cuentas).</summary>
        public List<ComprobanteData> Historial(string usuario, string cuenta)
        {
            var perfil = _perfiles.ExigirCliente(usuario);
            string idCliente = perfil.Cliente.IdCliente;
            IQueryable<PagoQR> consulta = _db.PagosQR.AsNoTracking().Include(p => p.Solicitud).Where(p => p.IdCliente == idCliente);

            if (!string.IsNullOrWhiteSpace(cuenta))
            {
                string c = cuenta.Trim();
                bool propia = _db.Cuentas.Any(x => x.IdCuenta == c && x.IdCliente == idCliente);
                if (!propia)
                    throw new AccesoDenegadoException("La cuenta no pertenece al cliente.");
                consulta = consulta.Where(p => p.IdCuentaOrigen == c);
            }

            var pagos = consulta.OrderByDescending(p => p.FechaPagoUtc).ToList();
            return ComoComprobantes(pagos);
        }

        private List<ComprobanteData> ComoComprobantes(List<PagoQR> pagos)
        {
            var idsEst = pagos.Where(p => p.Solicitud != null).Select(p => p.Solicitud.IdEstablecimiento).Distinct().ToList();
            var establecimientos = _db.Establecimientos.AsNoTracking()
                .Where(e => idsEst.Contains(e.IdEstablecimiento)).ToDictionary(e => e.IdEstablecimiento);
            var idsCli = pagos.Select(p => p.IdCliente).Distinct().ToList();
            var clientes = _db.Clientes.AsNoTracking()
                .Where(c => idsCli.Contains(c.IdCliente)).ToDictionary(c => c.IdCliente);

            return pagos.Select(p =>
            {
                Establecimiento e = null;
                if (p.Solicitud != null) establecimientos.TryGetValue(p.Solicitud.IdEstablecimiento, out e);
                BancoCliente cli;
                clientes.TryGetValue(p.IdCliente, out cli);
                return new ComprobanteData
                {
                    Referencia = p.Referencia,
                    Estado = p.Estado,
                    Importe = p.Importe,
                    Moneda = p.Moneda,
                    FechaPagoUtc = Fechas.Utc(p.FechaPagoUtc),
                    CuentaOrigen = p.IdCuentaOrigen,
                    CuentaDestino = p.IdCuentaDestino,
                    Cliente = cli != null ? cli.NombreCompleto : p.IdCliente,
                    NombreComercial = e != null ? e.NombreComercial : "(establecimiento no disponible)",
                    IdentificacionTributaria = e != null ? e.IdentificacionTributaria : "",
                    Descripcion = p.Solicitud != null ? p.Solicitud.Descripcion : null
                };
            }).ToList();
        }

        private static PagoQR BuscarPorClave(MashupContext db, string clave)
        {
            return db.PagosQR.AsNoTracking().FirstOrDefault(p => p.IdempotencyKey == clave);
        }

        private static Guid ValidarReintento(PagoQR pago, string idCliente)
        {
            if (pago.IdCliente != idCliente)
                throw new AccesoDenegadoException("La clave de idempotencia pertenece a otra operación.");
            return pago.Referencia;
        }

        /// <summary>Violación de UNIQUE en SQL Server: 2627 (restricción UNIQUE/PK) o 2601 (índice único).</summary>
        private static bool EsDuplicado(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                var sql = e as SqlException;
                if (sql != null && (sql.Number == 2627 || sql.Number == 2601))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Bloquea la solicitud hasta el COMMIT/ROLLBACK (UPDLOCK: otro pago del mismo QR espera; HOLDLOCK:
        /// mantiene el bloqueo dentro de READ COMMITTED) y la lee con LINQ. Debe llamarse dentro de una
        /// transacción. (EF6: DbSet.SqlQuery no respeta [Column]; se bloquea por SQL y luego se lee con LINQ.)
        /// </summary>
        internal static SolicitudPagoQR BloquearSolicitud(MashupContext db, string token)
        {
            var bloqueada = db.Database
                .SqlQuery<long>("SELECT id_solicitud FROM solicitudes_pago_qr WITH (UPDLOCK, ROWLOCK, HOLDLOCK) WHERE token = @token",
                    ParametroChar("@token", token, 64))
                .ToList();
            if (bloqueada.Count == 0) return null;
            long idBloqueada = bloqueada[0];
            return db.SolicitudesPagoQR.FirstOrDefault(s => s.IdSolicitud == idBloqueada);
        }

        /// <summary>Parámetro CHAR (no NVARCHAR) para comparar con columnas CHAR sin conversión implícita.</summary>
        private static SqlParameter ParametroChar(string nombre, string valor, int longitud)
        {
            return new SqlParameter(nombre, SqlDbType.Char, longitud) { Value = valor };
        }
    }
}
