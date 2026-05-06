namespace SmartBin.Web.Dtos;

public class MqttBinMeasurementMessage
{
    public string? BinId { get; set; }
    public decimal DistanceCm { get; set; }
    public decimal FillLevelPercent { get; set; }
    public DateTime? Timestamp { get; set; }
}
