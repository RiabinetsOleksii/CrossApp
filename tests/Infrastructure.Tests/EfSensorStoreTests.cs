using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

public sealed class EfSensorStoreTests
{
    private static string NewDatabasePath()
    {
        var directory = Path.Combine(Path.GetTempPath(), "CrossAppLab11Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, "test.db");
    }

    private static AppDbContext NewContext(string path)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={path}").Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void SyncStore_Persists_AnItem_AcrossDbContexts()
    {
        var path = NewDatabasePath();
        using (var db = NewContext(path))
        {
            db.Database.Migrate();
            var store = new EfSensorStore(db);
            store.Add(Sensor.Create("S-persist", "ESP-DEMO", "dht22", 1000));
        }
        using (var db = NewContext(path))
        {
            var sensor = new EfSensorStore(db).GetById("S-persist");
            Assert.NotNull(sensor);
            Assert.Equal("DHT22", sensor.Model);
            Assert.Equal(SensorStatus.New, sensor.Status);
        }
    }

    [Fact]
    public async Task AsyncStore_UpdatesAndReads_WithCancellationToken()
    {
        var path = NewDatabasePath();
        await using (var db = NewContext(path))
        {
            await db.Database.MigrateAsync();
            var store = new EfSensorStore(db);
            await store.AddAsync(Sensor.Create("S-async", "ESP-01", "DHT22", 1000));
            var active = Sensor.Create("S-async", "ESP-01", "DHT22", 2000);
            active.MountAndActivate("IoT Lab");
            await store.UpdateAsync(active);
        }
        await using (var db = NewContext(path))
        {
            var reloaded = await new EfSensorStore(db).GetByIdAsync("S-async");
            Assert.NotNull(reloaded);
            Assert.Equal(2000, reloaded.PingIntervalMs);
            Assert.Equal(SensorStatus.Active, reloaded.Status);
            Assert.Equal("IoT Lab", reloaded.Location);
        }
    }

    [Fact]
    public void OneSensor_ManyReadings_AndCascadeDelete()
    {
        var path = NewDatabasePath();
        using (var db = NewContext(path))
        {
            db.Database.Migrate();
            db.Sensors.Add(new SensorRow
            {
                Id = "S-readings", ControllerId = "ESP-01", Model = "DHT22",
                PingIntervalMs = 1000, Status = SensorStatus.New,
                Readings =
                [
                    new SensorReadingRow { Value = 20.1, Unit = "C", CapturedAtUtc = DateTimeOffset.UtcNow },
                    new SensorReadingRow { Value = 20.5, Unit = "C", CapturedAtUtc = DateTimeOffset.UtcNow.AddSeconds(1) }
                ]
            });
            db.SaveChanges();
            Assert.Equal(2, db.SensorReadings.Count());
        }
        using (var db = NewContext(path))
        {
            var sensor = db.Sensors.Include(x => x.Readings).Single(x => x.Id == "S-readings");
            Assert.Equal(2, sensor.Readings.Count);
            db.Sensors.Remove(sensor);
            db.SaveChanges();
            Assert.Empty(db.SensorReadings);
        }
    }
}
