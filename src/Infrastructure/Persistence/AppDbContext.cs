using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<SensorRow> Sensors => Set<SensorRow>();
    public DbSet<SensorReadingRow> SensorReadings => Set<SensorReadingRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var sensor = modelBuilder.Entity<SensorRow>();
        sensor.ToTable("Sensors");
        sensor.HasKey(x => x.Id);
        sensor.Property(x => x.Id).IsRequired().HasMaxLength(32);
        sensor.Property(x => x.ControllerId).IsRequired().HasMaxLength(80);
        sensor.Property(x => x.Model).IsRequired().HasMaxLength(100);
        sensor.Property(x => x.PingIntervalMs).IsRequired();
        sensor.Property(x => x.Location).HasMaxLength(200);
        sensor.Property(x => x.Status).HasConversion<string>().IsRequired().HasMaxLength(20);
        sensor.HasIndex(x => x.ControllerId);

        sensor.HasMany(x => x.Readings)
            .WithOne(x => x.Sensor)
            .HasForeignKey(x => x.SensorId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        var reading = modelBuilder.Entity<SensorReadingRow>();
        reading.ToTable("SensorReadings");
        reading.HasKey(x => x.Id);
        reading.Property(x => x.Id).ValueGeneratedOnAdd();
        reading.Property(x => x.SensorId).IsRequired().HasMaxLength(32);
        reading.Property(x => x.Value).IsRequired();
        reading.Property(x => x.Unit).IsRequired().HasMaxLength(24);
        reading.Property(x => x.CapturedAtUtc).IsRequired();
        reading.HasIndex(x => new { x.SensorId, x.CapturedAtUtc });
    }
}
