using SmartBin.Web.Domain;

namespace SmartBin.Web.Services;

public static class BinStatusCalculator
{
    public static BinStatus Calculate(decimal fillLevelPercent)
    {
        return fillLevelPercent switch
        {
            < 50 => BinStatus.Normal,
            < 80 => BinStatus.Alert,
            _ => BinStatus.Critical
        };
    }
}
