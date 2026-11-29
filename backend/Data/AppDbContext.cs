using IncidenciasFmo.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace IncidenciasFmo.Api.Data;

/// <summary>
/// Contexto de EF Core: mapea cada modelo a su tabla con Fluent API (snake_case en PostgreSQL).
/// Las columnas ENUM se leen como string; las escrituras las hacen las rutinas PL/pgSQL.
/// </summary>
public class AppDbContext : DbContext
{
    private const string Timestamp = "timestamp without time zone";

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UsuarioModel> Usuarios => Set<UsuarioModel>();
    public DbSet<SesionModel> Sesiones => Set<SesionModel>();
    public DbSet<EdificioModel> Edificios => Set<EdificioModel>();
    public DbSet<UbicacionModel> Ubicaciones => Set<UbicacionModel>();
    public DbSet<CategoriaDanoModel> Categorias => Set<CategoriaDanoModel>();
    public DbSet<ContadorReferenciaModel> ContadoresReferencia => Set<ContadorReferenciaModel>();
    public DbSet<IncidenciaModel> Incidencias => Set<IncidenciaModel>();
    public DbSet<EvidenciaModel> Evidencias => Set<EvidenciaModel>();
    public DbSet<ComprobanteModel> Comprobantes => Set<ComprobanteModel>();
    public DbSet<HistorialEstadoModel> HistorialEstados => Set<HistorialEstadoModel>();
    public DbSet<HistorialUrgenciaModel> HistorialUrgencias => Set<HistorialUrgenciaModel>();
    public DbSet<RedireccionModel> Redirecciones => Set<RedireccionModel>();
    public DbSet<ConformidadModel> Conformidades => Set<ConformidadModel>();
    public DbSet<NotificacionModel> Notificaciones => Set<NotificacionModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---------- Cuentas y sesiones ----------
        modelBuilder.Entity<UsuarioModel>(entity =>
        {
            entity.ToTable("usuario", "public");
            entity.HasKey(e => e.IdUsuario);

            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario").ValueGeneratedOnAdd();
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(80).IsRequired();
            entity.Property(e => e.Apellido).HasColumnName("apellido").HasMaxLength(80).IsRequired();
            entity.Property(e => e.Correo).HasColumnName("correo").HasMaxLength(120).IsRequired();
            entity.Property(e => e.ContrasenaHash).HasColumnName("contrasena_hash").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Departamento).HasColumnName("departamento").HasMaxLength(120).IsRequired();
            entity.Property(e => e.Rol).HasColumnName("rol").IsRequired();
            entity.Property(e => e.TipoComunidad).HasColumnName("tipo_comunidad");
            entity.Property(e => e.Unidad).HasColumnName("unidad");
            entity.Property(e => e.Activo).HasColumnName("activo").IsRequired();
            entity.Property(e => e.FechaRegistro).HasColumnName("fecha_registro").HasColumnType(Timestamp);
        });

        modelBuilder.Entity<SesionModel>(entity =>
        {
            entity.ToTable("sesion", "public");
            entity.HasKey(e => e.IdSesion);

            entity.Property(e => e.IdSesion).HasColumnName("id_sesion").ValueGeneratedOnAdd();
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.TokenHash).HasColumnName("token_hash").HasMaxLength(255).IsRequired();
            entity.Property(e => e.FechaInicio).HasColumnName("fecha_inicio").HasColumnType(Timestamp);
            entity.Property(e => e.UltimaActividad).HasColumnName("ultima_actividad").HasColumnType(Timestamp);
            entity.Property(e => e.Activa).HasColumnName("activa");

            entity.HasOne(e => e.Usuario)
                  .WithMany()
                  .HasForeignKey(e => e.IdUsuario);
        });

        // ---------- Catálogos ----------
        modelBuilder.Entity<EdificioModel>(entity =>
        {
            entity.ToTable("edificio", "public");
            entity.HasKey(e => e.IdEdificio);

            entity.Property(e => e.IdEdificio).HasColumnName("id_edificio").ValueGeneratedOnAdd();
            entity.Property(e => e.Codigo).HasColumnName("codigo").HasMaxLength(10).IsRequired();
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(80).IsRequired();
            entity.Property(e => e.Descripcion).HasColumnName("descripcion").HasMaxLength(200);
            entity.Property(e => e.Activo).HasColumnName("activo");
        });

        modelBuilder.Entity<UbicacionModel>(entity =>
        {
            entity.ToTable("ubicacion", "public");
            entity.HasKey(e => e.IdUbicacion);

            entity.Property(e => e.IdUbicacion).HasColumnName("id_ubicacion").ValueGeneratedOnAdd();
            entity.Property(e => e.IdEdificio).HasColumnName("id_edificio");
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Nivel).HasColumnName("nivel").HasMaxLength(20);
            entity.Property(e => e.Descripcion).HasColumnName("descripcion").HasMaxLength(200);
            entity.Property(e => e.Activo).HasColumnName("activo");

            entity.HasOne(e => e.Edificio)
                  .WithMany(ed => ed.Ubicaciones)
                  .HasForeignKey(e => e.IdEdificio);
        });

        modelBuilder.Entity<CategoriaDanoModel>(entity =>
        {
            entity.ToTable("categoria_dano", "public");
            entity.HasKey(e => e.IdCategoria);

            entity.Property(e => e.IdCategoria).HasColumnName("id_categoria").ValueGeneratedOnAdd();
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(60).IsRequired();
            entity.Property(e => e.Descripcion).HasColumnName("descripcion").HasMaxLength(200);
            entity.Property(e => e.UrgenciaSugerida).HasColumnName("urgencia_sugerida");
            entity.Property(e => e.Activo).HasColumnName("activo");
        });

        modelBuilder.Entity<ContadorReferenciaModel>(entity =>
        {
            entity.ToTable("contador_referencia", "public");
            entity.HasKey(e => e.Anio);

            entity.Property(e => e.Anio).HasColumnName("anio").ValueGeneratedNever();
            entity.Property(e => e.UltimoNumero).HasColumnName("ultimo_numero");
        });

        // ---------- Incidencias ----------
        modelBuilder.Entity<IncidenciaModel>(entity =>
        {
            entity.ToTable("incidencia", "public");
            entity.HasKey(e => e.IdIncidencia);

            entity.Property(e => e.IdIncidencia).HasColumnName("id_incidencia").ValueGeneratedOnAdd();
            entity.Property(e => e.NumeroReferencia).HasColumnName("numero_referencia").HasMaxLength(20).IsRequired();
            entity.Property(e => e.IdUsuarioReportante).HasColumnName("id_usuario_reportante");
            entity.Property(e => e.NombreReportanteExterno).HasColumnName("nombre_reportante_externo").HasMaxLength(160);
            entity.Property(e => e.IdUsuarioIngreso).HasColumnName("id_usuario_ingreso");
            entity.Property(e => e.Departamento).HasColumnName("departamento").HasMaxLength(120).IsRequired();
            entity.Property(e => e.IdCategoria).HasColumnName("id_categoria");
            entity.Property(e => e.IdUbicacion).HasColumnName("id_ubicacion");
            entity.Property(e => e.Estado).HasColumnName("estado").IsRequired();
            entity.Property(e => e.UrgenciaPropuesta).HasColumnName("urgencia_propuesta");
            entity.Property(e => e.Urgencia).HasColumnName("urgencia");
            entity.Property(e => e.UnidadDestino).HasColumnName("unidad_destino");
            entity.Property(e => e.Descripcion).HasColumnName("descripcion").IsRequired();
            entity.Property(e => e.FechaRegistro).HasColumnName("fecha_registro").HasColumnType(Timestamp);
            entity.Property(e => e.CriterioCierre).HasColumnName("criterio_cierre");
            entity.Property(e => e.FechaCierre).HasColumnName("fecha_cierre").HasColumnType(Timestamp);

            entity.HasOne(e => e.Reportante)
                  .WithMany()
                  .HasForeignKey(e => e.IdUsuarioReportante)
                  .IsRequired(false);

            entity.HasOne(e => e.UsuarioIngreso)
                  .WithMany()
                  .HasForeignKey(e => e.IdUsuarioIngreso);

            entity.HasOne(e => e.Categoria)
                  .WithMany()
                  .HasForeignKey(e => e.IdCategoria);

            entity.HasOne(e => e.Ubicacion)
                  .WithMany()
                  .HasForeignKey(e => e.IdUbicacion);
        });

        modelBuilder.Entity<EvidenciaModel>(entity =>
        {
            entity.ToTable("evidencia", "public");
            entity.HasKey(e => e.IdEvidencia);

            entity.Property(e => e.IdEvidencia).HasColumnName("id_evidencia").ValueGeneratedOnAdd();
            entity.Property(e => e.IdIncidencia).HasColumnName("id_incidencia");
            entity.Property(e => e.NombreArchivo).HasColumnName("nombre_archivo").HasMaxLength(150).IsRequired();
            entity.Property(e => e.RutaArchivo).HasColumnName("ruta_archivo").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Formato).HasColumnName("formato").IsRequired();
            entity.Property(e => e.TamanoBytes).HasColumnName("tamano_bytes");
            entity.Property(e => e.FechaSubida).HasColumnName("fecha_subida").HasColumnType(Timestamp);

            entity.HasOne(e => e.Incidencia)
                  .WithMany(i => i.Evidencias)
                  .HasForeignKey(e => e.IdIncidencia);
        });

        modelBuilder.Entity<ComprobanteModel>(entity =>
        {
            entity.ToTable("comprobante", "public");
            entity.HasKey(e => e.IdComprobante);

            entity.Property(e => e.IdComprobante).HasColumnName("id_comprobante").ValueGeneratedOnAdd();
            entity.Property(e => e.IdIncidencia).HasColumnName("id_incidencia");
            entity.Property(e => e.FechaHoraEmision).HasColumnName("fecha_hora_emision").HasColumnType(Timestamp);
            entity.Property(e => e.TiempoGeneracionMs).HasColumnName("tiempo_generacion_ms");

            entity.HasOne(e => e.Incidencia)
                  .WithOne(i => i.Comprobante)
                  .HasForeignKey<ComprobanteModel>(e => e.IdIncidencia);
        });

        // ---------- Bitácoras (relaciones M:N entre usuario e incidencia) ----------
        modelBuilder.Entity<HistorialEstadoModel>(entity =>
        {
            entity.ToTable("historial_estado", "public");
            entity.HasKey(e => e.IdHistorial);

            entity.Property(e => e.IdHistorial).HasColumnName("id_historial").ValueGeneratedOnAdd();
            entity.Property(e => e.IdIncidencia).HasColumnName("id_incidencia");
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.EstadoAnterior).HasColumnName("estado_anterior");
            entity.Property(e => e.EstadoNuevo).HasColumnName("estado_nuevo").IsRequired();
            entity.Property(e => e.FechaCambio).HasColumnName("fecha_cambio").HasColumnType(Timestamp);
            entity.Property(e => e.Comentario).HasColumnName("comentario").HasMaxLength(300);

            entity.HasOne(e => e.Incidencia)
                  .WithMany(i => i.HistorialEstados)
                  .HasForeignKey(e => e.IdIncidencia);
            entity.HasOne(e => e.Usuario)
                  .WithMany()
                  .HasForeignKey(e => e.IdUsuario);
        });

        modelBuilder.Entity<HistorialUrgenciaModel>(entity =>
        {
            entity.ToTable("historial_urgencia", "public");
            entity.HasKey(e => e.IdCambioUrgencia);

            entity.Property(e => e.IdCambioUrgencia).HasColumnName("id_cambio_urgencia").ValueGeneratedOnAdd();
            entity.Property(e => e.IdIncidencia).HasColumnName("id_incidencia");
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.UrgenciaAnterior).HasColumnName("urgencia_anterior");
            entity.Property(e => e.UrgenciaNueva).HasColumnName("urgencia_nueva").IsRequired();
            entity.Property(e => e.FechaCambio).HasColumnName("fecha_cambio").HasColumnType(Timestamp);

            entity.HasOne(e => e.Incidencia)
                  .WithMany(i => i.HistorialUrgencias)
                  .HasForeignKey(e => e.IdIncidencia);
            entity.HasOne(e => e.Usuario)
                  .WithMany()
                  .HasForeignKey(e => e.IdUsuario);
        });

        modelBuilder.Entity<RedireccionModel>(entity =>
        {
            entity.ToTable("redireccion", "public");
            entity.HasKey(e => e.IdRedireccion);

            entity.Property(e => e.IdRedireccion).HasColumnName("id_redireccion").ValueGeneratedOnAdd();
            entity.Property(e => e.IdIncidencia).HasColumnName("id_incidencia");
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.Tipo).HasColumnName("tipo").IsRequired();
            entity.Property(e => e.UnidadOrigen).HasColumnName("unidad_origen");
            entity.Property(e => e.UnidadDestino).HasColumnName("unidad_destino").IsRequired();
            entity.Property(e => e.Fecha).HasColumnName("fecha").HasColumnType(Timestamp);

            entity.HasOne(e => e.Incidencia)
                  .WithMany(i => i.Redirecciones)
                  .HasForeignKey(e => e.IdIncidencia);
            entity.HasOne(e => e.Usuario)
                  .WithMany()
                  .HasForeignKey(e => e.IdUsuario);
        });

        modelBuilder.Entity<ConformidadModel>(entity =>
        {
            entity.ToTable("conformidad", "public");
            entity.HasKey(e => e.IdConformidad);

            entity.Property(e => e.IdConformidad).HasColumnName("id_conformidad").ValueGeneratedOnAdd();
            entity.Property(e => e.IdIncidencia).HasColumnName("id_incidencia");
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.Conforme).HasColumnName("conforme");
            entity.Property(e => e.Observacion).HasColumnName("observacion").HasMaxLength(300);
            entity.Property(e => e.Fecha).HasColumnName("fecha").HasColumnType(Timestamp);

            entity.HasOne(e => e.Incidencia)
                  .WithMany(i => i.Conformidades)
                  .HasForeignKey(e => e.IdIncidencia);
            entity.HasOne(e => e.Usuario)
                  .WithMany()
                  .HasForeignKey(e => e.IdUsuario);
        });

        modelBuilder.Entity<NotificacionModel>(entity =>
        {
            entity.ToTable("notificacion", "public");
            entity.HasKey(e => e.IdNotificacion);

            entity.Property(e => e.IdNotificacion).HasColumnName("id_notificacion").ValueGeneratedOnAdd();
            entity.Property(e => e.IdIncidencia).HasColumnName("id_incidencia");
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.Tipo).HasColumnName("tipo").IsRequired();
            entity.Property(e => e.Mensaje).HasColumnName("mensaje").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Leida).HasColumnName("leida");
            entity.Property(e => e.FechaCreacion).HasColumnName("fecha_creacion").HasColumnType(Timestamp);

            entity.HasOne(e => e.Incidencia)
                  .WithMany(i => i.Notificaciones)
                  .HasForeignKey(e => e.IdIncidencia);
            entity.HasOne(e => e.Usuario)
                  .WithMany()
                  .HasForeignKey(e => e.IdUsuario);
        });
    }
}
