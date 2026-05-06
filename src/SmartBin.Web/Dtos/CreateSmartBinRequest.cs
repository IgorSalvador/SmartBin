namespace SmartBin.Web.Dtos;

public class CreateSmartBinRequest
{
    public string ExternalId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
}
