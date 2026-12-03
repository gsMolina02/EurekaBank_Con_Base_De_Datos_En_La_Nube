using System;
using System.Drawing;
using System.Windows.Forms;
using CLIESC_EuBank_RESTDOTNET_GR08.Services;

namespace CLIESC_EuBank_RESTDOTNET_GR08.views
{
    public partial class AccountClient : Form
    {
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string User { get; set; }

        public AccountClient()
        {
            InitializeComponent();
        }

        private async void AccountClient_Load_1(object sender, EventArgs e)
        {
            try
            {
                // GET /api/coreBancario/cuentas
                var cuentas = await Sesion.Api.GetAllAccountsAsync();

                var ctaActiva = Sesion.CuentaPrincipal(cuentas, User);
                string ctaPrincipal = ctaActiva?.Codigo ?? "";
                string nombre = ctaActiva?.NombreCliente ?? User ?? "";

                lblsubtitle.Text = $"👤 Sesión: {nombre} ({User})   |   ⭐ Tu Cuenta Principal: {ctaPrincipal}";

                GW_Clients.CellFormatting -= GW_Clients_CellFormatting;
                GW_Clients.CellFormatting += GW_Clients_CellFormatting;

                GW_Clients.DataSource = cuentas;

                GW_Clients.Font = new Font("Leelawadee UI", 9.5F, FontStyle.Regular);
                GW_Clients.ColumnHeadersDefaultCellStyle.Font = new Font("Leelawadee UI", 10F, FontStyle.Bold);

                if (GW_Clients.Columns["Codigo"] != null) GW_Clients.Columns["Codigo"].HeaderText = "Cuenta";
                if (GW_Clients.Columns["NombreCliente"] != null) GW_Clients.Columns["NombreCliente"].HeaderText = "Titular";
                if (GW_Clients.Columns["ContMov"] != null) GW_Clients.Columns["ContMov"].HeaderText = "N° Movimientos";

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
            else if (colName == "Saldo" && e.Value is decimal s)
            {
                e.Value = "$ " + s.ToString("N2");
                e.FormattingApplied = true;
            }
        }
    }
}
