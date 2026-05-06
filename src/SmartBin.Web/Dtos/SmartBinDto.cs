namespace SmartBin.Web.Dtos;

public class SmartBinDto
{
    public Guid Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public MeasurementDto? CurrentMeasurement { get; set; }
}
