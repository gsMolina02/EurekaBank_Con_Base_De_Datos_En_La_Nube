using System.Collections.Generic;
using System.Linq;

namespace WS_EuBank_SOAPDOTNET_GR08.Mashup
{
    /// <summary>Agencias activas con coordenadas (el navegador nunca se conecta a SQL Server).</summary>
    public class AgenciaService
    {
        private readonly MashupContext _db;

        public AgenciaService(MashupContext db)
        {
            _db = db;
        }

        public List<AgenciaData> ListarActivas()
        {
            return _db.Agencias.AsNoTracking()
                .Where(a => a.Estado == "ACTIVA")
                .OrderBy(a => a.Codigo)
                .ToList()
                .Select(a => new AgenciaData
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
                .ToList();
        }
    }
}
