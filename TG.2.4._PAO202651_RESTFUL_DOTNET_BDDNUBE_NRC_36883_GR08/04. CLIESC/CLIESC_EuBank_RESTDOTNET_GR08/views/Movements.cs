using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using CLIESC_EuBank_RESTDOTNET_GR08.Models;
using CLIESC_EuBank_RESTDOTNET_GR08.Services;

namespace CLIESC_EuBank_RESTDOTNET_GR08.views
{
    public partial class Movements : Form
    {
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string User { get; set; }
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool SoloMisMovimientos { get; set; } = true;

        public Movements()
        {
            InitializeComponent();
        }

        private async Task LoadMovements()
        {
            try
            {
                // GET /api/coreBancario/cuentas
                var cuentas = await Sesion.Api.GetAllAccountsAsync();

                var cuentasUsuario = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var ctaActiva = Sesion.CuentaPrincipal(cuentas, User);
                string nombre = ctaActiva?.NombreCliente ?? User ?? "";
                if (ctaActiva != null) cuentasUsuario.Add(ctaActiva.Codigo);

                if (SoloMisMovimientos)
                {
                    lblTitle.Text = "⭐ Mis Movimientos";
                    lblsubtitle.Text = $"👤 {nombre} ({User})   |   💳 Tus Cuentas: {string.Join(", ", cuentasUsuario)}";
                }
                else
                {
                    lblTitle.Text = "Movimientos Bancarios";
                    lblsubtitle.Text = $"Consulta general de todas las cuentas bancarias   |   👤 {nombre}";
                }

                var todosMovimientos = new List<Movement>();
                foreach (var cuenta in cuentas)
                {
                    if (SoloMisMovimientos && !cuentasUsuario.Contains(cuenta.Codigo))
                    {
                        continue;
                    }

                    try
                    {
                        // GET /api/coreBancario/movimientos/{cuenta}
                        todosMovimientos.AddRange(await Sesion.Api.GetMovementsAsync(cuenta.Codigo));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error obteniendo movimientos de cuenta {cuenta.Codigo}: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }

                var movimientosOrdenados = todosMovimientos
                    .OrderByDescending(m => m.Fecha)
                    .ThenByDescending(m => m.Numero)
                    .ToList();

                GW_Movements.CellFormatting -= GW_Movements_CellFormatting;
                GW_Movements.CellFormatting += GW_Movements_CellFormatting;

                GW_Movements.DataSource = movimientosOrdenados;
                GW_Movements.Refresh();

                // Formato y estilos uniformes con ajuste automatico para leer destinatario/remitente completo
                GW_Movements.Font = new Font("Leelawadee UI", 9.5F, FontStyle.Regular);
                GW_Movements.ColumnHeadersDefaultCellStyle.Font = new Font("Leelawadee UI", 10F, FontStyle.Bold);
                GW_Movements.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                GW_Movements.ScrollBars = ScrollBars.Both;

                if (GW_Movements.Columns["CodigoCuenta"] != null) GW_Movements.Columns["CodigoCuenta"].HeaderText = "Cuenta";
                if (GW_Movements.Columns["NombreCliente"] != null) GW_Movements.Columns["NombreCliente"].HeaderText = "Titular";
                if (GW_Movements.Columns["Numero"] != null) GW_Movements.Columns["Numero"].HeaderText = "N°";
                if (GW_Movements.Columns["Referencia"] != null) GW_Movements.Columns["Referencia"].HeaderText = "Para / De (Transferencia)";
                if (GW_Movements.Columns["SaldoActual"] != null) GW_Movements.Columns["SaldoActual"].HeaderText = "Saldo";
                if (GW_Movements.Columns["Accion"] != null) GW_Movements.Columns["Accion"].Visible = false;

                foreach (DataGridViewRow row in GW_Movements.Rows)
                {
                    string cta = row.Cells["CodigoCuenta"]?.Value?.ToString();
                    if (!string.IsNullOrEmpty(cta) && cuentasUsuario.Contains(cta))
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(240, 235, 255);
                        row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(135, 83, 243);
                        row.DefaultCellStyle.Font = new Font("Leelawadee UI", 9.5F, FontStyle.Bold);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al obtener movimientos: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GW_Movements_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string col = GW_Movements.Columns[e.ColumnIndex].Name;

            if (col == "Fecha" && e.Value is DateTime dt)
            {
                e.Value = dt.ToString("dd/MM/yyyy HH:mm:ss");
                e.FormattingApplied = true;
            }
            else if ((col == "Importe" || col == "SaldoActual") && e.Value is decimal val)
            {
                e.Value = col == "Importe"
                    ? (val < 0 ? "- " : "+ ") + "$ " + Math.Abs(val).ToString("N2")
                    : "$ " + val.ToString("N2");
                e.FormattingApplied = true;
            }
        }

        private void btn_Ingresar_Click(object sender, EventArgs e)
        {
            using (frmModalPersonalizado miModal = new frmModalPersonalizado() { User = User })
            {
                DialogResult resultado = miModal.ShowDialog();

                if (resultado == DialogResult.OK)
                {
                    CrearMovimiento(miModal.Tipo, miModal.CuentaOrigen, miModal.CuentaDestino, miModal.Importe);
                }
            }
        }

        private async void CrearMovimiento(string tipo, string cuentaOrigen, string cuentaDestino, decimal importe)
        {
            try
            {
                // POST /api/coreBancario/deposito | retiro | transferencia
                var resultado = await Sesion.Api.ProcessMovementAsync(new MovementRequest
                {
                    Tipo = tipo,
                    CuentaOrigen = cuentaOrigen,
                    CuentaDestino = tipo == "TRANSFERENCIA" ? cuentaDestino : null,
                    Importe = importe
                });

                if (resultado.Success)
                {
                    string detalle = $"{resultado.Message}\n\nN° Movimiento: {resultado.Nromov}\nNuevo saldo de {resultado.Cuenta}: $ {resultado.NuevoSaldo:N2}";
                    MessageBox.Show(detalle, "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    await LoadMovements();
                }
                else
                {
                    MessageBox.Show(resultado.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al crear movimiento: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void Movements_Load_1(object sender, EventArgs e)
        {
            await LoadMovements();
        }
    }
}
