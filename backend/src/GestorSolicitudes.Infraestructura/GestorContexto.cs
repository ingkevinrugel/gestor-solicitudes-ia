using GestorSolicitudes.Nucleo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestorSolicitudes.Infraestructura;

public sealed class GestorContexto(DbContextOptions<GestorContexto> opciones) : DbContext(opciones)
{
    public DbSet<Solicitud> Solicitudes => Set<Solicitud>();

    protected override void OnModelCreating(ModelBuilder modelo) => Configurar(modelo);

    private static void Configurar(ModelBuilder modelo)
    {
        modelo.Entity<Solicitud>(Configurar);
        modelo.Entity<CategoriaGuardada>(tabla =>
        {
            tabla.ToTable("Categorias").HasKey(c => c.Codigo);
            tabla.Property(c => c.Codigo).HasMaxLength(Catalogo.LongitudMaximaCodigo);
            tabla.Property(c => c.Responsable).HasMaxLength(Catalogo.LongitudMaximaResponsable);
        });
        modelo.Entity<UrgenciaGuardada>(tabla =>
        {
            tabla.ToTable("Urgencias").HasKey(u => u.Codigo);
            tabla.Property(u => u.Codigo).HasMaxLength(Catalogo.LongitudMaximaCodigo);
        });
        modelo.Entity<ExpresionGuardada>(tabla =>
        {
            tabla.ToTable("ExpresionesRevision").HasKey(e => e.Id);
            tabla.Property(e => e.Texto).HasMaxLength(Catalogo.LongitudMaximaExpresion);
        });
        modelo.Entity<GuiaGuardada>(tabla =>
        {
            tabla.ToTable("GuiaClasificacion").HasKey(g => g.Id);
            tabla.Property(g => g.Texto).HasMaxLength(Catalogo.LongitudMaximaGuia);
        });
        modelo.Entity<RespuestaGuardada>(tabla =>
        {
            tabla.ToTable("RespuestasPreparadas").HasKey(r => r.Codigo);
            tabla.Property(r => r.Codigo).HasMaxLength(Catalogo.LongitudMaximaCodigo);
            tabla.Property(r => r.Cuando).HasMaxLength(Catalogo.LongitudMaximaCuando);
            tabla.Property(r => r.Texto).HasMaxLength(Catalogo.LongitudMaximaTexto);
        });
        modelo.Entity<Producto>(tabla =>
        {
            tabla.ToTable("Productos").HasKey(p => p.Codigo);
            tabla.Property(p => p.Codigo).HasMaxLength(50);
            tabla.Property(p => p.Nombre).HasMaxLength(200);
            tabla.Property(p => p.Precio).HasPrecision(10, 2);
        });
        modelo.Entity<Pedido>(tabla =>
        {
            tabla.ToTable("Pedidos").HasKey(p => p.Numero);
            tabla.Property(p => p.Numero).HasMaxLength(20);
            tabla.Property(p => p.Correo).HasMaxLength(Solicitud.LongitudMaximaDato);
            tabla.Property(p => p.Estado).HasConversion<string>().HasMaxLength(20);
        });
        modelo.Entity<Usuario>(tabla =>
        {
            tabla.ToTable("Usuarios").HasKey(u => u.Id);
            tabla.Property(u => u.Cuenta).HasMaxLength(Usuario.LongitudMaximaCuenta);
            tabla.Property(u => u.Nombre).HasMaxLength(Usuario.LongitudMaximaNombre);
            tabla.Property(u => u.HashClave).HasMaxLength(500);
            tabla.HasIndex(u => u.Cuenta).IsUnique();
        });
    }

    private static void Configurar(EntityTypeBuilder<Solicitud> tabla)
    {
        tabla.ToTable("Solicitudes");

        // La tabla se ordena por un número creciente. Un Guid como orden físico la fragmentaría al crecer.
        tabla.HasKey(s => s.Id).IsClustered(false);
        tabla.Property(s => s.Id).ValueGeneratedNever();
        tabla.Property<long>("Secuencia").UseIdentityColumn();
        tabla.HasIndex("Secuencia").IsUnique().IsClustered();

        // Cambia en cada escritura y permite detectar dos ediciones a la vez.
        tabla.Property<byte[]>("Version").IsRowVersion();

        tabla.Property(s => s.Canal).HasMaxLength(Solicitud.LongitudMaximaDato);
        // Los identificadores de otros sistemas distinguen mayúsculas: «a1» y «A1» son dos envíos.
        tabla.Property(s => s.IdExterno).HasMaxLength(Solicitud.LongitudMaximaDato).UseCollation("Latin1_General_100_BIN2");
        tabla.Property(s => s.Contacto).HasMaxLength(Solicitud.LongitudMaximaDato);
        tabla.Property(s => s.Mensaje);
        tabla.Property(s => s.RecibidaEn);
        tabla.Property(s => s.Huella).HasMaxLength(64).IsFixedLength().IsUnicode(false);
        tabla.Property(s => s.Estado).HasConversion<string>().HasMaxLength(20);
        tabla.Property(s => s.MotivoRevision).HasConversion<string>().HasMaxLength(40);
        tabla.Property(s => s.Categoria).HasMaxLength(Catalogo.LongitudMaximaCodigo);
        tabla.Property(s => s.Urgencia).HasMaxLength(Catalogo.LongitudMaximaCodigo);
        tabla.Property(s => s.Responsable).HasMaxLength(Catalogo.LongitudMaximaResponsable);

        tabla.Property(s => s.Sugerencia).HasMaxLength(Solicitud.LongitudMaximaRespuesta);

        tabla.HasIndex(s => new { s.Canal, s.IdExterno }).IsUnique();
        tabla.HasIndex(s => new { s.Huella, s.RecibidaEn });
        tabla.HasIndex(nameof(Solicitud.Estado), "Secuencia");
        // Solo contiene las pendientes, así que sigue siendo pequeño aunque la tabla crezca.
        tabla.HasIndex(["Secuencia"], "IX_Solicitudes_AvisoPendiente").HasFilter("[AvisoPendiente] = 1");
        tabla.HasIndex(s => s.RecibidaEn).IncludeProperties(s => s.Categoria);

        tabla.OwnsMany(s => s.Cambios, cambio =>
        {
            cambio.ToTable("CambiosClasificacion");
            cambio.HasIndex(c => c.Fecha);
            cambio.Property(c => c.Persona).HasMaxLength(Solicitud.LongitudMaximaDato);
            cambio.Property(c => c.CategoriaAnterior).HasMaxLength(Catalogo.LongitudMaximaCodigo);
            cambio.Property(c => c.UrgenciaAnterior).HasMaxLength(Catalogo.LongitudMaximaCodigo);
            cambio.Property(c => c.CategoriaNueva).HasMaxLength(Catalogo.LongitudMaximaCodigo);
            cambio.Property(c => c.UrgenciaNueva).HasMaxLength(Catalogo.LongitudMaximaCodigo);
        });

        tabla.Ignore(s => s.Correo);
        tabla.OwnsMany(s => s.Mensajes, mensaje =>
        {
            mensaje.ToTable("MensajesCliente");
            mensaje.HasKey(m => m.Id);
            mensaje.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
            mensaje.Property(m => m.Texto).HasMaxLength(Solicitud.LongitudMaximaRespuesta);
            mensaje.Property(m => m.Autor).HasMaxLength(Solicitud.LongitudMaximaDato);
            // Solo contiene los que faltan por salir, igual que el índice de los avisos.
            mensaje.HasIndex(["Id"], "IX_MensajesCliente_Pendientes").HasFilter("[EnviadoEn] IS NULL");
            mensaje.HasIndex(["Id"], "IX_MensajesCliente_Persona").HasFilter("[Tipo] = 'Persona'");
        });

        tabla.OwnsMany(s => s.Intentos, intento =>
        {
            intento.ToTable("IntentosClasificacion");
            intento.Property(i => i.Modelo).HasMaxLength(100);
            intento.Property(i => i.VersionInstrucciones).HasMaxLength(50);
            intento.Property(i => i.Resultado).HasConversion<string>().HasMaxLength(30);
            intento.Property(i => i.Duracion).HasColumnName("DuracionMs").HasConversion(
                duracion => duracion.Ticks / TimeSpan.TicksPerMillisecond,
                milisegundos => new TimeSpan(milisegundos * TimeSpan.TicksPerMillisecond));
        });
    }
}
