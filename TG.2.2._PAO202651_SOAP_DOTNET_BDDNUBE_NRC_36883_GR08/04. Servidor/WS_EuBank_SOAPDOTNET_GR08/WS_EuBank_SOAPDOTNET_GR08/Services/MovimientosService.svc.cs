using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using WS_EuBank_SOAPDOTNET_GR08.DB;

namespace WS_EuBank_SOAPDOTNET_GR08
{
    public class MovimientosService : IMovimientosService
    {
        private const string EmpleadoDefault = "0001";
        private const string TipoDeposito = "003";
        private const string TipoRetiro = "004";
        private const string TipoTransferenciaSalida = "009";
        private const string TipoTransferenciaIngreso = "008";

        private static string GetStr(SqlDataReader rd, string col)
        {
            int idx = rd.GetOrdinal(col);
            return rd.IsDBNull(idx) ? null : rd.GetString(idx).Trim();
        }

        private static decimal GetDec(SqlDataReader rd, string col) => rd.GetDecimal(rd.GetOrdinal(col));
        private static int GetInt(SqlDataReader rd, string col) => rd.GetInt32(rd.GetOrdinal(col));
        private static DateTime GetDt(SqlDataReader rd, string col) => rd.GetDateTime(rd.GetOrdinal(col));

        public List<CuentaData> GetDatosCuentas()
        {
            var lista = new List<CuentaData>();
            const string sql = @"
                SELECT c.chr_cuencodigo,
                       m.vch_monedescripcion AS moneda,
                       c.dec_cuensaldo,
                       c.vch_cuenestado,
                       LTRIM(RTRIM(CONCAT(cl.vch_clienombre, ' ', cl.vch_cliepaterno, ' ', cl.vch_cliematerno))) AS nombre_cliente,
                       cl.vch_clieemail,
                       cl.vch_clietelefono
                FROM Cuenta c
                INNER JOIN Cliente cl ON c.chr_cliecodigo = cl.chr_cliecodigo
                INNER JOIN Moneda m ON c.chr_monecodigo = m.chr_monecodigo
                OPTION (LOOP JOIN)";

            using (var cn = ConexionBD.ObtenerConexion())
            using (var cmd = new SqlCommand(sql, cn))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    lista.Add(new CuentaData
                    {
                        Codigo = GetStr(rd, "chr_cuencodigo"),
                        Moneda = GetStr(rd, "moneda"),
                        Saldo = GetDec(rd, "dec_cuensaldo"),
                        Estado = GetStr(rd, "vch_cuenestado"),
                        NombreCliente = GetStr(rd, "nombre_cliente"),
                        EmailCliente = GetStr(rd, "vch_clieemail") ?? "",
                        TelefonoCliente = GetStr(rd, "vch_clietelefono") ?? ""
                    });
                }
            }
            return lista.OrderBy(c => c.Codigo).ToList();
        }

        public List<MovimientoData> GetMovimientos(string cuenta = null)
        {
            var rawItems = new List<Tuple<MovimientoData, decimal>>();
            string sql = @"
                SELECT m.int_movinumero,
                       m.dtt_movifecha,
                       tm.chr_tipocodigo,
                       tm.vch_tipodescripcion,
                       tm.vch_tipoaccion,
                       m.dec_moviimporte,
                       m.chr_cuenreferencia,
                       m.chr_cuencodigo,
                       c.dec_cuensaldo,
                       LTRIM(RTRIM(CONCAT(cl.vch_clienombre, ' ', cl.vch_cliepaterno, ' ', cl.vch_cliematerno))) AS nombre_cliente,
                       CASE
                           WHEN clref.chr_cliecodigo IS NULL THEN NULL
                           ELSE LTRIM(RTRIM(CONCAT(clref.vch_clienombre, ' ', clref.vch_cliepaterno, ' ', clref.vch_cliematerno)))
                       END AS nombre_referencia
                FROM Movimiento m
                INNER JOIN Cuenta c ON m.chr_cuencodigo = c.chr_cuencodigo
                INNER JOIN Cliente cl ON c.chr_cliecodigo = cl.chr_cliecodigo
                INNER JOIN TipoMovimiento tm ON m.chr_tipocodigo = tm.chr_tipocodigo
                LEFT JOIN Cuenta cref ON m.chr_cuenreferencia = cref.chr_cuencodigo
                LEFT JOIN Cliente clref ON cref.chr_cliecodigo = clref.chr_cliecodigo";

            bool filtrar = !string.IsNullOrWhiteSpace(cuenta) && cuenta != "?";
            if (filtrar)
            {
                sql += " WHERE m.chr_cuencodigo = @cuenta";
            }
            sql += " OPTION (LOOP JOIN)";

            using (var cn = ConexionBD.ObtenerConexion())
            using (var cmd = new SqlCommand(sql, cn))
            {
                if (filtrar)
                {
                    cmd.Parameters.AddWithValue("@cuenta", cuenta.Trim());
                }
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string tipoCod = GetStr(rd, "chr_tipocodigo");
                        string tipoDesc = GetStr(rd, "vch_tipodescripcion");
                        string accion = GetStr(rd, "vch_tipoaccion");
                        decimal imp = GetDec(rd, "dec_moviimporte") * (accion == "INGRESO" ? 1m : -1m);

                        string refCuenta = GetStr(rd, "chr_cuenreferencia");
                        string nombreRef = GetStr(rd, "nombre_referencia");
                        string referenciaFormateada = null;
                        if (!string.IsNullOrWhiteSpace(refCuenta))
                        {
                            string prefijo = tipoCod == "009" ? "Para: " : tipoCod == "008" ? "De: " : "Ref: ";
                            referenciaFormateada = !string.IsNullOrWhiteSpace(nombreRef)
                                ? $"{prefijo}{nombreRef} ({refCuenta})"
                                : $"{prefijo}{refCuenta}";
                        }

                        var md = new MovimientoData
                        {
                            Numero = GetInt(rd, "int_movinumero"),
                            Fecha = GetDt(rd, "dtt_movifecha"),
                            Tipo = tipoDesc,
                            Importe = imp,
                            Referencia = referenciaFormateada,
                            CodigoCuenta = GetStr(rd, "chr_cuencodigo"),
                            NombreCliente = GetStr(rd, "nombre_cliente")
                        };
                        rawItems.Add(Tuple.Create(md, GetDec(rd, "dec_cuensaldo")));
                    }
                }
            }

            foreach (var grp in rawItems.GroupBy(x => x.Item1.CodigoCuenta))
            {
                var ordered = grp.OrderBy(x => x.Item1.Fecha).ThenBy(x => x.Item1.Numero).ToList();
                decimal saldoActual = ordered.Last().Item2 - ordered.Sum(x => x.Item1.Importe);
                foreach (var item in ordered)
                {
                    saldoActual += item.Item1.Importe;
                    item.Item1.SaldoActual = saldoActual;
                }
            }

            return rawItems
                .Select(x => x.Item1)
                .OrderByDescending(m => m.Fecha)
                .ThenByDescending(m => m.Numero)
                .ToList();
        }

        public ResultadoOperacion ProcesarMovimiento(string tipo, string cuentaOrigen, string cuentaDestino, decimal importe)
        {
            if (importe <= 0)
                return new ResultadoOperacion(-1, "El monto debe ser mayor a cero.");

            switch ((tipo ?? "").Trim().ToUpperInvariant())
            {
                case "DEPOSITO":
                    return Deposito(cuentaOrigen, importe)
                        ? new ResultadoOperacion(1, "Depósito realizado exitosamente.")
                        : new ResultadoOperacion(-1, "Error al realizar el depósito.");
                case "RETIRO":
                    return Retiro(cuentaOrigen, importe)
                        ? new ResultadoOperacion(1, "Retiro realizado exitosamente.")
                        : new ResultadoOperacion(-1, "Error al realizar el retiro. Verifique saldo suficiente.");
                case "TRANSFERENCIA":
                    if (string.IsNullOrWhiteSpace(cuentaDestino))
                        return new ResultadoOperacion(-1, "Cuenta destino requerida para transferencia.");
                    string mensajeTransferencia;
                    return Transferencia(cuentaOrigen, cuentaDestino, importe, out mensajeTransferencia)
                        ? new ResultadoOperacion(1, mensajeTransferencia)
                        : new ResultadoOperacion(-1, mensajeTransferencia ?? "Error al realizar la transferencia. Verifique cuentas y saldo.");
                default:
                    return new ResultadoOperacion(-1, "Tipo de movimiento no válido.");
            }
        }

        private bool Deposito(string cuenta, decimal monto)
        {
            using (var cn = ConexionBD.ObtenerConexion())
            using (var tx = cn.BeginTransaction())
            {
                try
                {
                    decimal saldo;
                    int cont;
                    const string qLock = "SELECT dec_cuensaldo, int_cuencontmov FROM Cuenta WITH (UPDLOCK, ROWLOCK) WHERE chr_cuencodigo = @c AND vch_cuenestado = 'ACTIVO'";
                    using (var cmd = new SqlCommand(qLock, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", cuenta.Trim());
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) return false;
                            saldo = GetDec(rd, "dec_cuensaldo");
                            cont = GetInt(rd, "int_cuencontmov");
                        }
                    }

                    int nextNum = cont + 1;
                    decimal nuevoSaldo = saldo + monto;

                    const string qUpd = "UPDATE Cuenta SET dec_cuensaldo = @s, int_cuencontmov = @n WHERE chr_cuencodigo = @c";
                    using (var cmd = new SqlCommand(qUpd, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@s", nuevoSaldo);
                        cmd.Parameters.AddWithValue("@n", nextNum);
                        cmd.Parameters.AddWithValue("@c", cuenta.Trim());
                        cmd.ExecuteNonQuery();
                    }

                    const string qIns = @"INSERT INTO Movimiento(chr_cuencodigo, int_movinumero, dtt_movifecha, chr_emplcodigo, chr_tipocodigo, dec_moviimporte, chr_cuenreferencia)
                                          VALUES (@c, @n, GETDATE(), @e, @t, @m, NULL)";
                    using (var cmd = new SqlCommand(qIns, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", cuenta.Trim());
                        cmd.Parameters.AddWithValue("@n", nextNum);
                        cmd.Parameters.AddWithValue("@e", EmpleadoDefault);
                        cmd.Parameters.AddWithValue("@t", TipoDeposito);
                        cmd.Parameters.AddWithValue("@m", monto);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return true;
                }
                catch
                {
                    tx.Rollback();
                    return false;
                }
            }
        }

        private bool Retiro(string cuenta, decimal monto)
        {
            using (var cn = ConexionBD.ObtenerConexion())
            using (var tx = cn.BeginTransaction())
            {
                try
                {
                    decimal saldo;
                    int cont;
                    const string qLock = "SELECT dec_cuensaldo, int_cuencontmov FROM Cuenta WITH (UPDLOCK, ROWLOCK) WHERE chr_cuencodigo = @c AND vch_cuenestado = 'ACTIVO'";
                    using (var cmd = new SqlCommand(qLock, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", cuenta.Trim());
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) return false;
                            saldo = GetDec(rd, "dec_cuensaldo");
                            cont = GetInt(rd, "int_cuencontmov");
                        }
                    }

                    if (saldo < monto) return false;

                    int nextNum = cont + 1;
                    decimal nuevoSaldo = saldo - monto;

                    const string qUpd = "UPDATE Cuenta SET dec_cuensaldo = @s, int_cuencontmov = @n WHERE chr_cuencodigo = @c";
                    using (var cmd = new SqlCommand(qUpd, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@s", nuevoSaldo);
                        cmd.Parameters.AddWithValue("@n", nextNum);
                        cmd.Parameters.AddWithValue("@c", cuenta.Trim());
                        cmd.ExecuteNonQuery();
                    }

                    const string qIns = @"INSERT INTO Movimiento(chr_cuencodigo, int_movinumero, dtt_movifecha, chr_emplcodigo, chr_tipocodigo, dec_moviimporte, chr_cuenreferencia)
                                          VALUES (@c, @n, GETDATE(), @e, @t, @m, NULL)";
                    using (var cmd = new SqlCommand(qIns, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", cuenta.Trim());
                        cmd.Parameters.AddWithValue("@n", nextNum);
                        cmd.Parameters.AddWithValue("@e", EmpleadoDefault);
                        cmd.Parameters.AddWithValue("@t", TipoRetiro);
                        cmd.Parameters.AddWithValue("@m", monto);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return true;
                }
                catch
                {
                    tx.Rollback();
                    return false;
                }
            }
        }

        private bool Transferencia(string cuentaOrigen, string cuentaDestino, decimal monto, out string mensaje)
        {
            mensaje = null;
            cuentaOrigen = (cuentaOrigen ?? "").Trim();
            cuentaDestino = (cuentaDestino ?? "").Trim();
            if (cuentaOrigen == cuentaDestino)
            {
                mensaje = "La cuenta de origen y destino no pueden ser iguales.";
                return false;
            }

            using (var cn = ConexionBD.ObtenerConexion())
            using (var tx = cn.BeginTransaction())
            {
                try
                {
                    decimal saldoOri, saldoDest;
                    int contOri, contDest;
                    const string qLock = "SELECT dec_cuensaldo, int_cuencontmov, chr_monecodigo FROM Cuenta WITH (UPDLOCK, ROWLOCK) WHERE chr_cuencodigo = @c AND vch_cuenestado = 'ACTIVO'";

                    using (var cmd = new SqlCommand(qLock, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", cuentaOrigen);
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read())
                            {
                                mensaje = "Cuenta origen no encontrada o inactiva.";
                                return false;
                            }
                            saldoOri = GetDec(rd, "dec_cuensaldo");
                            contOri = GetInt(rd, "int_cuencontmov");
                        }
                    }
                    if (saldoOri < monto)
                    {
                        mensaje = "Saldo insuficiente en la cuenta de origen.";
                        return false;
                    }

                    using (var cmd = new SqlCommand(qLock, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", cuentaDestino);
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read())
                            {
                                mensaje = "Cuenta destino no encontrada o inactiva.";
                                return false;
                            }
                            saldoDest = GetDec(rd, "dec_cuensaldo");
                            contDest = GetInt(rd, "int_cuencontmov");
                        }
                    }

                    // Todas las cuentas operan en Dólares Estadounidenses (USD $) sin conversión
                    decimal montoDestino = monto;

                    int nextOri = contOri + 1;
                    int nextDest = contDest + 1;

                    const string qUpd = "UPDATE Cuenta SET dec_cuensaldo = @s, int_cuencontmov = @n WHERE chr_cuencodigo = @c";
                    using (var cmd = new SqlCommand(qUpd, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@s", saldoOri - monto);
                        cmd.Parameters.AddWithValue("@n", nextOri);
                        cmd.Parameters.AddWithValue("@c", cuentaOrigen);
                        cmd.ExecuteNonQuery();
                    }
                    using (var cmd = new SqlCommand(qUpd, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@s", saldoDest + montoDestino);
                        cmd.Parameters.AddWithValue("@n", nextDest);
                        cmd.Parameters.AddWithValue("@c", cuentaDestino);
                        cmd.ExecuteNonQuery();
                    }

                    const string qIns = @"INSERT INTO Movimiento(chr_cuencodigo, int_movinumero, dtt_movifecha, chr_emplcodigo, chr_tipocodigo, dec_moviimporte, chr_cuenreferencia)
                                          VALUES (@c, @n, GETDATE(), @e, @t, @m, @r)";
                    using (var cmd = new SqlCommand(qIns, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", cuentaOrigen);
                        cmd.Parameters.AddWithValue("@n", nextOri);
                        cmd.Parameters.AddWithValue("@e", EmpleadoDefault);
                        cmd.Parameters.AddWithValue("@t", TipoTransferenciaSalida);
                        cmd.Parameters.AddWithValue("@m", monto);
                        cmd.Parameters.AddWithValue("@r", cuentaDestino);
                        cmd.ExecuteNonQuery();
                    }
                    using (var cmd = new SqlCommand(qIns, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", cuentaDestino);
                        cmd.Parameters.AddWithValue("@n", nextDest);
                        cmd.Parameters.AddWithValue("@e", EmpleadoDefault);
                        cmd.Parameters.AddWithValue("@t", TipoTransferenciaIngreso);
                        cmd.Parameters.AddWithValue("@m", montoDestino);
                        cmd.Parameters.AddWithValue("@r", cuentaOrigen);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    mensaje = "Transferencia realizada exitosamente.";
                    return true;
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    mensaje = $"Error en la transacción: {ex.Message}";
                    return false;
                }
            }
        }

        public List<string> GetTiposMovimiento()
        {
            return new List<string> { "DEPOSITO", "RETIRO", "TRANSFERENCIA" };
        }
    }
}
