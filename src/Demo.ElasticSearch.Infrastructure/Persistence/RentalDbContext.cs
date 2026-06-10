using Demo.ElasticSearch.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Demo.ElasticSearch.Infrastructure.Persistence;

public sealed class RentalDbContext(DbContextOptions<RentalDbContext> options) : DbContext(options)
{
    public DbSet<RentalHouse> RentalHouses => Set<RentalHouse>();
    public DbSet<Occupancy> Occupancies => Set<Occupancy>();
    public DbSet<Occupant> Occupants => Set<Occupant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RentalHouse>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ListingCode).IsUnique();
            entity.Property(x => x.ListingCode).HasMaxLength(64);
            entity.Property(x => x.Street).HasMaxLength(200);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.PostalCode).HasMaxLength(30);
            entity.Property(x => x.Country).HasMaxLength(100);
            entity.Property(x => x.MonthlyRent).HasColumnType("numeric(10,2)");
            entity.HasMany(x => x.Occupancies).WithOne(x => x.RentalHouse).HasForeignKey(x => x.RentalHouseId);
        });

        modelBuilder.Entity<Occupancy>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasMany(x => x.Occupants).WithOne(x => x.Occupancy).HasForeignKey(x => x.OccupancyId);
        });

        modelBuilder.Entity<Occupant>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FirstName).HasMaxLength(120);
            entity.Property(x => x.LastName).HasMaxLength(120);
            entity.Property(x => x.Email).HasMaxLength(200);
            entity.Property(x => x.PhoneNumber).HasMaxLength(40);
            entity.Property(x => x.GovernmentId).HasMaxLength(40);
        });
    }
}
