namespace SmartBin.Web.Options;

public class MqttOptions
{
    public const string SectionName = "Mqtt";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1883;
    public string Topic { get; set; } = "lixeira/nivel";
    public string ClientId { get; set; } = "smartbin-web-subscriber";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public bool UseTls { get; set; }
    public int ReconnectDelaySeconds { get; set; } = 5;
}
