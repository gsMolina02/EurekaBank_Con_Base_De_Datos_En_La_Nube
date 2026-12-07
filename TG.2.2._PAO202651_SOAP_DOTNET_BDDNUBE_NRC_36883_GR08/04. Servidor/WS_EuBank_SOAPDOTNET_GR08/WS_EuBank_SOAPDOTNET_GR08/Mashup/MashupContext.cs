using System;
using System.Data.Entity;
using System.Data.SqlClient;
using WS_EuBank_SOAPDOTNET_GR08.DB;

namespace WS_EuBank_SOAPDOTNET_GR08.Mashup
{
    /// <summary>
    /// Contexto Entity Framework 6 del MASHUP (proveedor SQL Server de EF6, EntityFramework.SqlServer, incluido
    /// en el paquete EntityFramework 6.5.1; configurado por código: no requiere cambios en Web.config).
    /// Usa la MISMA cadena de conexión que el resto del servicio SOAP (ConexionBD: variable
    /// EUREKABANK_AWS_CONNECTION_STRING -> Web.config EurekaBankDB -> respaldo AWS RDS).
    /// No hay migraciones: el esquema lo crea 03. BDD/MASHUP_DOTNET_Tablas.sql.
    /// </summary>
    public class MashupContext : DbContext
    {
        static MashupContext()
        {
            // El esquema existe en SQL Server: EF no debe crearlo ni consultar __MigrationHistory.
            Database.SetInitializer<MashupContext>(null);
        }

        public MashupContext() : base(new SqlConnection(ConexionBD.ObtenerConnectionString()), true)
        {
            Configuration.LazyLoadingEnabled = false;
            Configuration.ProxyCreationEnabled = false;
        }

        public DbSet<BancoCliente> Clientes { get; set; }
        public DbSet<BancoCuenta> Cuentas { get; set; }
        public DbSet<BancoMovimiento> Movimientos { get; set; }
        public DbSet<BancoUsuario> Usuarios { get; set; }
        public DbSet<BancoEmpleado> Empleados { get; set; }
        public DbSet<BancoPermiso> Permisos { get; set; }
        public DbSet<Establecimiento> Establecimientos { get; set; }
        public DbSet<SolicitudPagoQR> SolicitudesPagoQR { get; set; }
        public DbSet<PagoQR> PagosQR { get; set; }
        public DbSet<Agencia> Agencias { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            // Columnas de texto CHAR/VARCHAR (no NVARCHAR): parámetros varchar, sin conversiones implícitas.
            modelBuilder.Properties<string>().Configure(c => c.IsUnicode(false));
            // Fechas *_utc en DATETIME2 (EF6 usaría DATETIME por defecto); Movimiento.dtt_movifecha es DATE.
            modelBuilder.Properties<DateTime>().Configure(c => c.HasColumnType("datetime2"));
            modelBuilder.Entity<BancoMovimiento>().Property(m => m.Fecha).HasColumnType("date");

            modelBuilder.Entity<BancoMovimiento>().HasKey(m => new { m.IdCuenta, m.Numero });
            modelBuilder.Entity<BancoPermiso>().HasKey(p => new { p.IdEmpleado, p.Modulo });

            modelBuilder.Entity<BancoCuenta>().Property(c => c.Saldo).HasPrecision(12, 2);
            modelBuilder.Entity<BancoMovimiento>().Property(m => m.Importe).HasPrecision(12, 2);
            modelBuilder.Entity<SolicitudPagoQR>().Property(s => s.Importe).HasPrecision(15, 2);
            modelBuilder.Entity<PagoQR>().Property(p => p.Importe).HasPrecision(15, 2);
            modelBuilder.Entity<Agencia>().Property(a => a.Latitud).HasPrecision(10, 7);
            modelBuilder.Entity<Agencia>().Property(a => a.Longitud).HasPrecision(10, 7);

            modelBuilder.Entity<PagoQR>()
                .HasRequired(p => p.Solicitud)
                .WithMany()
                .HasForeignKey(p => p.IdSolicitud)
                .WillCascadeOnDelete(false);
        }
    }
}
