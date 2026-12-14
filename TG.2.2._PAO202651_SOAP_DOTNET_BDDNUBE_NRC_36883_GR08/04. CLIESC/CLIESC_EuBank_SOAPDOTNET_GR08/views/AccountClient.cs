using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CLIESC_EuBank_SOAPDOTNET_GR08.MovimientosService;
using CLIESC_EuBank_SOAPDOTNET_GR08.Services;

namespace CLIESC_EuBank_SOAPDOTNET_GR08.views
{
    public partial class AccountClient : Form
    {
        public string User { get; set; }

        public AccountClient()
        {
            InitializeComponent();
        }

        private async void AccountClient_Load_1(object sender, EventArgs e)
        {
            try
            {
                string u = (User ?? "").Trim().ToLower();
                var client = ServidorUsuario.CrearMovimientos();
                var cuentas = await client.GetDatosCuentasAsync();

                string ctaPrincipal = "";
                string nombre = User ?? "";
                if (cuentas != null && cuentas.Length > 0)
                {
                    var ctaActiva = cuentas.FirstOrDefault(c =>
                        (!string.IsNullOrEmpty(c.NombreCliente) && c.NombreCliente.ToLower().Contains(u)) ||
                        (!string.IsNullOrEmpty(c.EmailCliente) && c.EmailCliente.ToLower().Contains(u)))
                        ?? cuentas[0];
                    ctaPrincipal = ctaActiva.Codigo;
                    nombre = ctaActiva.NombreCliente;
                }

                lblsubtitle.Text = $"👤 Sesión: {nombre} ({User})   |   ⭐ Tu Cuenta Principal: {ctaPrincipal}";

                GW_Clients.CellFormatting -= GW_Clients_CellFormatting;
                GW_Clients.CellFormatting += GW_Clients_CellFormatting;

                GW_Clients.DataSource = cuentas;

                GW_Clients.Font = new Font("Leelawadee UI", 9.5F, FontStyle.Regular);
                GW_Clients.ColumnHeadersDefaultCellStyle.Font = new Font("Leelawadee UI", 10F, FontStyle.Bold);

                // Resaltar la fila de la cuenta del usuario en color distintivo
                foreach (DataGridViewRow row in GW_Clients.Rows)
                {
                    if (row.Cells["Codigo"]?.Value?.ToString() == ctaPrincipal)
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(235, 230, 255);
                        row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(135, 83, 243);
                        row.DefaultCellStyle.Font = new Font("Leelawadee UI", 9.5F, FontStyle.Bold);
                    }
                    else
                    {
                        row.DefaultCellStyle.Font = new Font("Leelawadee UI", 9.5F, FontStyle.Regular);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al obtener cuentas: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GW_Clients_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string colName = GW_Clients.Columns[e.ColumnIndex].Name;

            if (colName == "Moneda" && e.Value != null)
            {
                e.Value = e.Value.ToString() + " ($)";
                e.FormattingApplied = true;
            }
            else if (colName == "Saldo" && e.Value != null)
            {
                if (decimal.TryParse(e.Value.ToString(), out decimal s))
                {
                    e.Value = "$ " + s.ToString("N2");
                    e.FormattingApplied = true;
                }
            }
        }
    }
}
