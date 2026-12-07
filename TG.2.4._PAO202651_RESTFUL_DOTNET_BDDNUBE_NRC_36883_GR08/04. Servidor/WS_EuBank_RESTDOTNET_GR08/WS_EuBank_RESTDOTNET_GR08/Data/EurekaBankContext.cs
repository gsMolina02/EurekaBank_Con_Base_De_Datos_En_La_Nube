using Microsoft.EntityFrameworkCore;
using WS_EuBank_RESTDOTNET_GR08.Models.Mashup;

namespace WS_EuBank_RESTDOTNET_GR08.Data
{
    /// <summary>
    /// Contexto de Entity Framework Core del MASHUP (proveedor Microsoft.EntityFrameworkCore.SqlServer,
    /// SQL Server 2019 Express / AWS RDS). El esquema lo crea 03. BDD/MASHUP_DOTNET_Tablas.sql (sin
    /// migraciones automáticas: las tablas del core bancario las crea Crea_BD.sql). Las operaciones
    /// existentes del core bancario siguen usando ADO.NET (EurekaService).
    /// </summary>
    public class EurekaBankContext : DbContext
    {
        public EurekaBankContext(DbContextOptions<EurekaBankContext> options) : base(options) { }

        /// <summary>
        /// Todas las columnas de texto del esquema son CHAR/VARCHAR (no NCHAR/NVARCHAR): los parámetros se
        /// envían como varchar para que SQL Server use los índices sin conversiones implícitas.
        /// </summary>
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<string>().AreUnicode(false);
        }

        public DbSet<Cliente> Clientes => Set<Cliente>();
        public DbSet<Cuenta> Cuentas => Set<Cuenta>();
        public DbSet<Movimiento> Movimientos => Set<Movimiento>();
        public DbSet<Usuario> Usuarios => Set<Usuario>();
        public DbSet<Empleado> Empleados => Set<Empleado>();
        public DbSet<Permiso> Permisos => Set<Permiso>();
        public DbSet<Establecimiento> Establecimientos => Set<Establecimiento>();
        public DbSet<SolicitudPagoQR> SolicitudesPagoQR => Set<SolicitudPagoQR>();
        public DbSet<PagoQR> PagosQR => Set<PagoQR>();
        public DbSet<Agencia> Agencias => Set<Agencia>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Cliente>()
                .HasMany(c => c.Cuentas)
                .WithOne(c => c.Cliente)
                .HasForeignKey(c => c.IdCliente);

            modelBuilder.Entity<Movimiento>()
                .HasKey(m => new { m.IdCuenta, m.Numero });

            modelBuilder.Entity<Permiso>()
                .HasKey(p => new { p.IdEmpleado, p.Modulo });

            modelBuilder.Entity<Usuario>()
                .HasOne(u => u.Empleado)
                .WithMany()
                .HasForeignKey(u => u.IdEmpleado);

            modelBuilder.Entity<Establecimiento>()
                .HasOne(e => e.CuentaReceptora)
                .WithMany()
                .HasForeignKey(e => e.IdCuentaReceptora)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Establecimiento>()
                .HasIndex(e => e.IdCuentaReceptora)
                .IsUnique();

            modelBuilder.Entity<SolicitudPagoQR>()
                .HasIndex(s => s.Token)
                .IsUnique();

            // Las columnas *_utc se guardan como DATETIME2 en UTC; al leerlas se marcan como UTC.
            var utc = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            modelBuilder.Entity<SolicitudPagoQR>().Property(s => s.FechaCreacionUtc).HasConversion(utc);
            modelBuilder.Entity<SolicitudPagoQR>().Property(s => s.FechaExpiracionUtc).HasConversion(utc);
            modelBuilder.Entity<PagoQR>().Property(p => p.FechaPagoUtc).HasConversion(utc);

            // Referencia (Guid) <-> UNIQUEIDENTIFIER: tipo nativo de SQL Server.
            modelBuilder.Entity<PagoQR>()
                .HasIndex(p => p.Referencia)
                .IsUnique();

            // INSERT sin OUTPUT directo: pagos_qr admite triggers (auditoría) sin romper SaveChanges.
            modelBuilder.Entity<PagoQR>()
                .ToTable(t => t.UseSqlOutputClause(false));

            modelBuilder.Entity<PagoQR>()
                .HasIndex(p => p.IdSolicitud)
                .IsUnique();

            modelBuilder.Entity<PagoQR>()
                .HasIndex(p => p.IdempotencyKey)
                .IsUnique();

            modelBuilder.Entity<PagoQR>()
                .HasOne(p => p.Solicitud)
                .WithMany()
                .HasForeignKey(p => p.IdSolicitud)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
