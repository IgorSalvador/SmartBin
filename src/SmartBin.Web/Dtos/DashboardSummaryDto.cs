namespace SmartBin.Web.Dtos;

public class DashboardSummaryDto
{
    public int TotalBins { get; set; }
    public int NormalBins { get; set; }
    public int AlertBins { get; set; }
    public int CriticalBins { get; set; }
    public MeasurementDto? LastMeasurement { get; set; }
    public IReadOnlyList<SmartBinDto> Bins { get; set; } = Array.Empty<SmartBinDto>();
}
