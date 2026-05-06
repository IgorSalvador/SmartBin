using SmartBin.Web.Domain;

namespace SmartBin.Web.Dtos;

public class MeasurementDto
{
    public Guid Id { get; set; }
    public string BinId { get; set; } = string.Empty;
    public decimal DistanceCm { get; set; }
    public decimal FillLevelPercent { get; set; }
    public BinStatus Status { get; set; }
    public DateTime MeasuredAtUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
}
