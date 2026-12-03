using CLIMOV_EurekaBank_RESTDOTNET_GR08.Services;

namespace CLIMOV_EurekaBank_RESTDOTNET_GR08.Helpers
{
    public static class UserInfoHelper
    {
        public static (string Titular, List<string> CuentasAsignadas, string Rol) GetInfo(string user, IReadOnlyList<AccountSummary>? cuentasBD = null)
        {
            string u = (user ?? "").Trim().ToLower();
            if (cuentasBD != null && cuentasBD.Count > 0)
            {
                var match = cuentasBD.FirstOrDefault(c =>
                    (!string.IsNullOrEmpty(c.NombreCliente) && c.NombreCliente.ToLower().Contains(u)) ||
                    (!string.IsNullOrEmpty(c.Email) && c.Email.ToLower().Contains(u)))
                    ?? cuentasBD[0];
                return (match.NombreCliente, new List<string> { match.Codigo }, "Usuario AWS RDS");
            }
            return (!string.IsNullOrEmpty(user) ? user : "Usuario", new List<string>(), "Usuario del Sistema");
        }
    }
}
