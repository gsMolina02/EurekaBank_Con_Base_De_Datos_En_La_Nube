using Microsoft.EntityFrameworkCore;
using WS_EuBank_RESTDOTNET_GR08.Data;
using WS_EuBank_RESTDOTNET_GR08.Models.Mashup;

namespace WS_EuBank_RESTDOTNET_GR08.Services.Mashup
{
    /// <summary>Agencias activas con coordenadas (el navegador nunca se conecta a SQL Server).</summary>
    public class AgenciaService
    {
        private readonly EurekaBankContext _db;

        public AgenciaService(EurekaBankContext db)
        {
            _db = db;
        }

        public Task<List<AgenciaDto>> ListarActivasAsync() =>
            _db.Agencias.AsNoTracking()
                .Where(a => a.Estado == "ACTIVA")
                .OrderBy(a => a.Codigo)
                .Select(a => new AgenciaDto
                {
                    IdAgencia = a.IdAgencia,
                    Codigo = a.Codigo,
                    Nombre = a.Nombre,
                    Direccion = a.Direccion,
                    Ciudad = a.Ciudad,
                    Telefono = a.Telefono,
                    Horario = a.Horario,
                    Latitud = a.Latitud,
                    Longitud = a.Longitud
                })
                .ToListAsync();
    }
}
