namespace SmartBin.Web.Domain;

public class SmartBin
{
    public Guid Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }

    public ICollection<BinMeasurement> Measurements { get; set; } = new List<BinMeasurement>();
}
