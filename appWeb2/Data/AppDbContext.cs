using appWeb2.Models;
using Microsoft.EntityFrameworkCore;

namespace appWeb2.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options){}

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Videojuegos> Videojuegos { get; set; }

        public DbSet<Compra> Compras { get; set; }

        public DbSet<Categoria> Categorias { get; set; }

        public DbSet<DetalleCompra> detalle_compra { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Correo)
                .IsUnique();

            modelBuilder.Entity<Compra>()
                .HasOne(c => c.Usuario)
                .WithMany(u => u.Compras)
                .HasForeignKey(c => c.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            //modelBuilder.Entity<Compra>()
            //    .HasOne(c => c.Videojuegos)
            //    .WithMany(v => v.Compras)
            //    .HasForeignKey(c => c.VideojuegoId)
            //    .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
