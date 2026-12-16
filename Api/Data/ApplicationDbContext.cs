using Microsoft.EntityFrameworkCore;
using MyLittleRPG.Api.Models;

namespace MyLittleRPG.Api.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Pokemon> Pokemons { get; set; }
        
        public DbSet<Tuile> Tuiles { get; set; }

        public DbSet<Utilisateur> Utilisateurs { get; set; }

        public DbSet<Personnage> Personnages { get; set; }

        public DbSet<InstanceMonstre> InstancesMonstres { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Tuile>()
                .HasOne(t => t.Monstre)
                .WithOne()
                .HasForeignKey<InstanceMonstre>(m => new { m.PositionX, m.PositionY });
        }
    }
}
