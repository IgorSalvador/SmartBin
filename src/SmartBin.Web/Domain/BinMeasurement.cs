namespace SmartBin.Web.Domain;

public class BinMeasurement
{
    public Guid Id { get; set; }
    public Guid SmartBinId { get; set; }

    public decimal DistanceCm { get; set; }
    public decimal FillLevelPercent { get; set; }
    public BinStatus Status { get; set; }

    public DateTime MeasuredAtUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; }

    public SmartBin SmartBin { get; set; } = null!;
}
