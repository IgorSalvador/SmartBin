using Microsoft.EntityFrameworkCore;
using SmartBin.Web.Domain;

namespace SmartBin.Web.Data;

public class SmartBinDbContext : DbContext
{
    public SmartBinDbContext(DbContextOptions<SmartBinDbContext> options) : base(options)
    {
    }

    public DbSet<SmartBin.Web.Domain.SmartBin> SmartBins => Set<SmartBin.Web.Domain.SmartBin>();
    public DbSet<BinMeasurement> BinMeasurements => Set<BinMeasurement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SmartBin.Web.Domain.SmartBin>(entity =>
        {
            entity.ToTable("smart_bins");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id)
                .HasColumnName("id");

            entity.Property(x => x.ExternalId)
                .HasColumnName("external_id")
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.ExternalId)
                .IsUnique();

            entity.Property(x => x.Name)
                .HasColumnName("name")
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(x => x.Location)
                .HasColumnName("location")
                .HasMaxLength(200);

            entity.Property(x => x.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true);

            entity.Property(x => x.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .IsRequired();

            entity.HasMany(x => x.Measurements)
                .WithOne(x => x.SmartBin)
                .HasForeignKey(x => x.SmartBinId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BinMeasurement>(entity =>
        {
            entity.ToTable("bin_measurements");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id)
                .HasColumnName("id");

            entity.Property(x => x.SmartBinId)
                .HasColumnName("smart_bin_id")
                .IsRequired();

            entity.HasIndex(x => new { x.SmartBinId, x.MeasuredAtUtc });

            entity.Property(x => x.DistanceCm)
                .HasColumnName("distance_cm")
                .HasPrecision(8, 2)
                .IsRequired();

            entity.Property(x => x.FillLevelPercent)
                .HasColumnName("fill_level_percent")
                .HasPrecision(5, 2)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.MeasuredAtUtc)
                .HasColumnName("measured_at_utc")
                .IsRequired();

            entity.Property(x => x.ReceivedAtUtc)
                .HasColumnName("received_at_utc")
                .IsRequired();
        });
    }
}
