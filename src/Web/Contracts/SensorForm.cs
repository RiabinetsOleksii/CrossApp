using System.ComponentModel.DataAnnotations;
using CrossApp.Contracts;
namespace Web.Contracts;

public sealed class SensorForm
{
    [Required(ErrorMessage = "Вкажіть контролер."), StringLength(80, ErrorMessage = "Максимум 80 символів.")]
    public string ControllerId { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть модель."), StringLength(100, ErrorMessage = "Максимум 100 символів.")]
    public string Model { get; set; } = "";
    [Range(1, 86_400_000, ErrorMessage = "Інтервал: від 1 до 86400000 мс.")]
    public int PingIntervalMs { get; set; } = 1000;
    [StringLength(200, ErrorMessage = "Максимум 200 символів.")]
    public string? Location { get; set; }
    [EnumDataType(typeof(SensorState), ErrorMessage = "Невідомий статус.")]
    public SensorState Status { get; set; } = SensorState.New;
    // Conditional location requirement and transition rules are enforced only by the API.
    public SaveSensorRequest ToRequest() => new(ControllerId, Model, PingIntervalMs, Location, Status);
    public static SensorForm FromDto(SensorDto dto) => new()
    { ControllerId = dto.ControllerId, Model = dto.Model, PingIntervalMs = dto.PingIntervalMs,
      Location = dto.Location, Status = dto.Status };
}
