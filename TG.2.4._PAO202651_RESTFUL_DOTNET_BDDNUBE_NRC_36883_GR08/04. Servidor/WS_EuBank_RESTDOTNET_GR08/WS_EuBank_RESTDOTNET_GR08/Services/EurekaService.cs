using System.Globalization;
using MySqlConnector;
using WS_EuBank_RESTDOTNET_GR08.DB;
using WS_EuBank_RESTDOTNET_GR08.Models;

namespace WS_EuBank_RESTDOTNET_GR08.Services
{
    /// <summary>
    /// Servicio transaccional del Core Bancario EurekaBank con control ACID en MySQL
    /// (SELECT ... FOR UPDATE + COMMIT / ROLLBACK).
    /// Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
    /// </summary>
    public class EurekaService
    {
        public const string EmpleadoDefault = "0001";
        private const string TipoDeposito = "003";
        private const string TipoRetiro = "004";
        private const string TipoTransferenciaIngreso = "008";
        private const string TipoTransferenciaSalida = "009";

        private const string SelectCuenta =
            "SELECT c.chr_cuencodigo, c.dec_cuensaldo, c.vch_cuenestado, c.int_cuencontmov, " +
            "TRIM(CONCAT(cl.vch_clienombre, ' ', cl.vch_cliepaterno, ' ', cl.vch_cliematerno)) AS titular, " +
            "m.vch_monedescripcion " +
            "FROM Cuenta c " +
            "JOIN Cliente cl ON c.chr_cliecodigo = cl.chr_cliecodigo " +
            "JOIN Moneda m ON c.chr_monecodigo = m.chr_monecodigo ";

        private const string UpdateCuenta =
            "UPDATE Cuenta SET dec_cuensaldo = @saldo, int_cuencontmov = @cont WHERE chr_cuencodigo = @cuenta";

        private const string InsertMovimiento =
            "INSERT INTO Movimiento(chr_cuencodigo, int_movinumero, dtt_movifecha, chr_emplcodigo, chr_tipocodigo, dec_moviimporte, chr_cuenreferencia) " +
            "VALUES (@cuenta, @nromov, SYSDATE(), @emp, @tipo, @importe, @ref)";

        private static string Dinero(decimal valor) => valor.ToString("F2", CultureInfo.InvariantCulture);

        // ===================================================================
        // CONSULTAS
        // ===================================================================

        public async Task<bool> ValidarIngresoAsync(string? usuario, string? clave)
        {
            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(clave))
                return false;

            const string sql =
                "SELECT COUNT(*) FROM Usuario " +
                "WHERE LOWER(vch_emplusuario) = LOWER(@usuario) AND vch_emplclave = @clave AND vch_emplestado = 'ACTIVO'";

            await using var cn = await AccesoDB.ObtenerConexionAsync();
            await using var cmd = new MySqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@usuario", usuario.Trim());
            cmd.Parameters.AddWithValue("@clave", clave.Trim());
            long total = Convert.ToInt64(await cmd.ExecuteScalarAsync());
            return total > 0;
        }

        public async Task<List<CuentaDto>> ListarCuentasAsync()
        {
            var lista = new List<CuentaDto>();
            await using var cn = await AccesoDB.ObtenerConexionAsync();
            await using var cmd = new MySqlCommand(SelectCuenta + "ORDER BY c.chr_cuencodigo", cn);
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                lista.Add(LeerCuenta(rd));
            }
            return lista;
        }

        public async Task<CuentaDto?> ObtenerCuentaAsync(string cuenta)
        {
            await using var cn = await AccesoDB.ObtenerConexionAsync();
            await using var cmd = new MySqlCommand(SelectCuenta + "WHERE c.chr_cuencodigo = @cuenta", cn);
            cmd.Parameters.AddWithValue("@cuenta", (cuenta ?? "").Trim());
            await using var rd = await cmd.ExecuteReaderAsync();
            return await rd.ReadAsync() ? LeerCuenta(rd) : null;
        }

        private static CuentaDto LeerCuenta(MySqlDataReader rd) => new CuentaDto
        {
            Cuenta = rd.GetString("chr_cuencodigo"),
            Saldo = rd.GetDecimal("dec_cuensaldo"),
            Estado = rd.GetString("vch_cuenestado"),
            ContMov = rd.GetInt32("int_cuencontmov"),
            Cliente = rd.GetString("titular"),
            Moneda = rd.GetString("vch_monedescripcion")
        };

        public async Task<List<MovimientoDto>> LeerMovimientosAsync(string cuenta)
        {
            const string sql =
                "SELECT m.chr_cuencodigo AS cuenta, m.int_movinumero AS nromov, m.dtt_movifecha AS fecha, " +
                "t.chr_tipocodigo AS tipocod, t.vch_tipodescripcion AS tipo, t.vch_tipoaccion AS accion, " +
                "m.dec_moviimporte AS importe, m.chr_cuenreferencia AS cuenref, " +
                "TRIM(CONCAT(clref.vch_clienombre, ' ', clref.vch_cliepaterno, ' ', clref.vch_cliematerno)) AS nombreref " +
                "FROM TipoMovimiento t INNER JOIN Movimiento m ON t.chr_tipocodigo = m.chr_tipocodigo " +
                "LEFT JOIN Cuenta cref ON m.chr_cuenreferencia = cref.chr_cuencodigo " +
                "LEFT JOIN Cliente clref ON cref.chr_cliecodigo = clref.chr_cliecodigo " +
                "WHERE m.chr_cuencodigo = @cuenta " +
                "ORDER BY m.int_movinumero";

            var lista = new List<MovimientoDto>();
            await using var cn = await AccesoDB.ObtenerConexionAsync();
            await using var cmd = new MySqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@cuenta", (cuenta ?? "").Trim());
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                string tipoDesc = rd.GetString("tipo");
                string tipoCod = rd.GetString("tipocod");
                string accion = rd.GetString("accion");
                string? cuenRef = rd.IsDBNull(rd.GetOrdinal("cuenref")) ? null : rd.GetString("cuenref");
                string? nombreRef = rd.IsDBNull(rd.GetOrdinal("nombreref")) ? null : rd.GetString("nombreref");

                if (!string.IsNullOrWhiteSpace(cuenRef))
                {
                    string prefijo = (tipoCod == TipoTransferenciaSalida || accion.Equals("SALIDA", StringComparison.OrdinalIgnoreCase))
                        ? "Para: " : "De: ";
                    string detalle = !string.IsNullOrWhiteSpace(nombreRef)
                        ? $"{prefijo}{nombreRef.Trim()} ({cuenRef.Trim()})"
                        : $"{prefijo}{cuenRef.Trim()}";
                    tipoDesc = $"{tipoDesc} | {detalle}";
                }

                lista.Add(new MovimientoDto
                {
                    Cuenta = rd.GetString("cuenta"),
                    Nromov = rd.GetInt32("nromov"),
                    Fecha = rd.GetDateTime("fecha"),
                    Tipo = tipoDesc,
                    Accion = accion,
                    Importe = rd.GetDecimal("importe")
                });
            }
            return lista;
        }

        // ===================================================================
        // OPERACIONES TRANSACCIONALES (ACID)
        // ===================================================================

        public Task<OperationResult> RegistrarDepositoAsync(string? cuenta, decimal importe, string? codEmp)
            => RegistrarMovimientoSimpleAsync("DEPOSITO", TipoDeposito, cuenta, importe, codEmp);

        public Task<OperationResult> RegistrarRetiroAsync(string? cuenta, decimal importe, string? codEmp)
            => RegistrarMovimientoSimpleAsync("RETIRO", TipoRetiro, cuenta, importe, codEmp);

        /// <summary>Deposito (003) o Retiro (004) sobre una sola cuenta.</summary>
        private async Task<OperationResult> RegistrarMovimientoSimpleAsync(
            string tipoOperacion, string tipoCodigo, string? cuenta, decimal importe, string? codEmp)
        {
            cuenta = (cuenta ?? "").Trim();
            codEmp = string.IsNullOrWhiteSpace(codEmp) ? EmpleadoDefault : codEmp.Trim();
            bool esRetiro = tipoCodigo == TipoRetiro;

            var result = new OperationResult { TipoOperacion = tipoOperacion, Cuenta = cuenta, Importe = importe };

            if (cuenta.Length == 0)
                return Fallo(result, "Debe indicar el número de cuenta.");
            if (importe <= 0)
                return Fallo(result, "El monto debe ser mayor a cero.");

            MySqlConnection? cn = null;
            MySqlTransaction? tx = null;
            try
            {
                cn = await AccesoDB.ObtenerConexionAsync();
                tx = await cn.BeginTransactionAsync();

                const string qLock =
                    "SELECT c.dec_cuensaldo, c.int_cuencontmov, " +
                    "TRIM(CONCAT(cl.vch_clienombre, ' ', cl.vch_cliepaterno)) AS titular " +
                    "FROM Cuenta c JOIN Cliente cl ON c.chr_cliecodigo = cl.chr_cliecodigo " +
                    "WHERE c.chr_cuencodigo = @cuenta AND c.vch_cuenestado = 'ACTIVO' FOR UPDATE";

                decimal saldo;
                int cont;
                string titular;
                await using (var cmd = new MySqlCommand(qLock, cn, tx))
                {
                    cmd.Parameters.AddWithValue("@cuenta", cuenta);
                    await using var rd = await cmd.ExecuteReaderAsync();
                    if (!await rd.ReadAsync())
                        throw new OperacionException($"La cuenta {cuenta} no existe o no está activa.");
                    saldo = rd.GetDecimal("dec_cuensaldo");
                    cont = rd.GetInt32("int_cuencontmov");
                    titular = rd.GetString("titular");
                }

                if (esRetiro && saldo < importe)
                    throw new OperacionException($"Saldo insuficiente. Saldo disponible: ${Dinero(saldo)}");

                saldo = esRetiro ? saldo - importe : saldo + importe;
                cont++;

                await ActualizarCuentaAsync(cn, tx, cuenta, saldo, cont);
                await InsertarMovimientoAsync(cn, tx, cuenta, cont, codEmp, tipoCodigo, importe, null);

                await tx.CommitAsync();

                result.Success = true;
                result.Message = esRetiro ? "Retiro realizado exitosamente." : "Depósito realizado exitosamente.";
                result.Nromov = cont;
                result.NuevoSaldo = saldo;
                result.Titular = titular;
                return result;
            }
            catch (Exception ex)
            {
                await RollbackSilenciosoAsync(tx);
                return Fallo(result, ex.Message);
            }
            finally
            {
                if (tx != null) await tx.DisposeAsync();
                if (cn != null) await cn.DisposeAsync();
            }
        }

        /// <summary>Transferencia: 009 (salida) en origen y 008 (ingreso) en destino, con chr_cuenreferencia.</summary>
        public async Task<OperationResult> RegistrarTransferenciaAsync(
            string? cuentaOrigen, string? cuentaDestino, decimal importe, string? codEmp)
        {
            cuentaOrigen = (cuentaOrigen ?? "").Trim();
            cuentaDestino = (cuentaDestino ?? "").Trim();
            codEmp = string.IsNullOrWhiteSpace(codEmp) ? EmpleadoDefault : codEmp.Trim();

            var result = new OperationResult
            {
                TipoOperacion = "TRANSFERENCIA",
                Cuenta = cuentaOrigen,
                CuentaDestino = cuentaDestino,
                Importe = importe
            };

            if (cuentaOrigen.Length == 0 || cuentaDestino.Length == 0)
                return Fallo(result, "Debe indicar la cuenta de origen y la cuenta destino.");
            if (cuentaOrigen == cuentaDestino)
                return Fallo(result, "La cuenta de origen y destino no pueden ser iguales.");
            if (importe <= 0)
                return Fallo(result, "El monto debe ser mayor a cero.");

            MySqlConnection? cn = null;
            MySqlTransaction? tx = null;
            try
            {
                cn = await AccesoDB.ObtenerConexionAsync();
                tx = await cn.BeginTransactionAsync();

                // Se bloquean ambas cuentas en una sola sentencia, recorriendo la PK en orden ascendente:
                // dos transferencias cruzadas (A->B y B->A) adquieren los bloqueos en el mismo orden y no se interbloquean.
                const string qLock =
                    "SELECT c.chr_cuencodigo, c.dec_cuensaldo, c.int_cuencontmov, " +
                    "TRIM(CONCAT(cl.vch_clienombre, ' ', cl.vch_cliepaterno)) AS titular " +
                    "FROM Cuenta c JOIN Cliente cl ON c.chr_cliecodigo = cl.chr_cliecodigo " +
                    "WHERE c.chr_cuencodigo IN (@origen, @destino) AND c.vch_cuenestado = 'ACTIVO' " +
                    "ORDER BY c.chr_cuencodigo FOR UPDATE";

                var cuentas = new Dictionary<string, (decimal Saldo, int Cont, string Titular)>();
                await using (var cmd = new MySqlCommand(qLock, cn, tx))
                {
                    cmd.Parameters.AddWithValue("@origen", cuentaOrigen);
                    cmd.Parameters.AddWithValue("@destino", cuentaDestino);
                    await using var rd = await cmd.ExecuteReaderAsync();
                    while (await rd.ReadAsync())
                    {
                        cuentas[rd.GetString("chr_cuencodigo").Trim()] =
                            (rd.GetDecimal("dec_cuensaldo"), rd.GetInt32("int_cuencontmov"), rd.GetString("titular"));
                    }
                }

                if (!cuentas.TryGetValue(cuentaOrigen, out var origen))
                    throw new OperacionException($"La cuenta de origen {cuentaOrigen} no existe o no está activa.");
                if (origen.Saldo < importe)
                    throw new OperacionException($"Saldo insuficiente en cuenta origen. Saldo disponible: ${Dinero(origen.Saldo)}");
                if (!cuentas.TryGetValue(cuentaDestino, out var destino))
                    throw new OperacionException($"La cuenta de destino {cuentaDestino} no existe o no está activa.");

                // Todas las cuentas operan en Dolares (USD) 1:1 sin conversion de moneda
                decimal nuevoSaldoOrigen = origen.Saldo - importe;
                int contOrigen = origen.Cont + 1;
                decimal nuevoSaldoDestino = destino.Saldo + importe;
                int contDestino = destino.Cont + 1;

                await ActualizarCuentaAsync(cn, tx, cuentaOrigen, nuevoSaldoOrigen, contOrigen);
                await ActualizarCuentaAsync(cn, tx, cuentaDestino, nuevoSaldoDestino, contDestino);
                await InsertarMovimientoAsync(cn, tx, cuentaOrigen, contOrigen, codEmp, TipoTransferenciaSalida, importe, cuentaDestino);
                await InsertarMovimientoAsync(cn, tx, cuentaDestino, contDestino, codEmp, TipoTransferenciaIngreso, importe, cuentaOrigen);

                await tx.CommitAsync();

                result.Success = true;
                result.Message = $"Transferencia de ${Dinero(importe)} a {destino.Titular} ({cuentaDestino}) realizada exitosamente.";
                result.Nromov = contOrigen;
                result.NuevoSaldo = nuevoSaldoOrigen;
                result.Titular = origen.Titular;
                return result;
            }
            catch (Exception ex)
            {
                await RollbackSilenciosoAsync(tx);
                return Fallo(result, ex.Message);
            }
            finally
            {
                if (tx != null) await tx.DisposeAsync();
                if (cn != null) await cn.DisposeAsync();
            }
        }

        // ===================================================================
        // AUXILIARES
        // ===================================================================

        private static async Task ActualizarCuentaAsync(MySqlConnection cn, MySqlTransaction tx, string cuenta, decimal saldo, int cont)
        {
            await using var cmd = new MySqlCommand(UpdateCuenta, cn, tx);
            cmd.Parameters.AddWithValue("@saldo", saldo);
            cmd.Parameters.AddWithValue("@cont", cont);
            cmd.Parameters.AddWithValue("@cuenta", cuenta);
            await cmd.ExecuteNonQueryAsync();
        }

        private static async Task InsertarMovimientoAsync(MySqlConnection cn, MySqlTransaction tx, string cuenta, int nromov,
            string codEmp, string tipo, decimal importe, string? cuentaReferencia)
        {
            await using var cmd = new MySqlCommand(InsertMovimiento, cn, tx);
            cmd.Parameters.AddWithValue("@cuenta", cuenta);
            cmd.Parameters.AddWithValue("@nromov", nromov);
            cmd.Parameters.AddWithValue("@emp", codEmp);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            cmd.Parameters.AddWithValue("@importe", importe);
            cmd.Parameters.AddWithValue("@ref", (object?)cuentaReferencia ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }

        private static async Task RollbackSilenciosoAsync(MySqlTransaction? tx)
        {
            if (tx == null) return;
            try { await tx.RollbackAsync(); } catch { /* la conexion pudo haberse perdido */ }
        }

        private static OperationResult Fallo(OperationResult result, string mensaje)
        {
            result.Success = false;
            result.Message = mensaje;
            return result;
        }

        /// <summary>Error de regla de negocio (cuenta inexistente, saldo insuficiente...) que provoca rollback.</summary>
        private sealed class OperacionException : Exception
        {
            public OperacionException(string message) : base(message) { }
        }
    }
}
