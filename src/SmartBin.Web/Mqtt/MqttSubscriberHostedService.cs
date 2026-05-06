using System.Buffers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MQTTnet;
using SmartBin.Web.Dtos;
using SmartBin.Web.Options;
using SmartBin.Web.Services;

namespace SmartBin.Web.Mqtt;

public class MqttSubscriberHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MqttSubscriberHostedService> _logger;
    private readonly MqttOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;

    private IMqttClient? _mqttClient;

    public MqttSubscriberHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<MqttOptions> options,
        ILogger<MqttSubscriberHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var mqttFactory = new MqttClientFactory();

        _mqttClient = mqttFactory.CreateMqttClient();

        _mqttClient.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;

        _mqttClient.DisconnectedAsync += args =>
        {
            if (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning("Cliente MQTT desconectado do broker.");
            }

            return Task.CompletedTask;
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_mqttClient.IsConnected)
                {
                    var mqttClientOptions = BuildClientOptions();

                    _logger.LogInformation(
                        "Conectando ao broker MQTT {Host}:{Port}, tópico {Topic}.",
                        _options.Host,
                        _options.Port,
                        _options.Topic);

                    await _mqttClient.ConnectAsync(mqttClientOptions, stoppingToken);

                    var subscribeOptions = mqttFactory
                        .CreateSubscribeOptionsBuilder()
                        .WithTopicFilter(_options.Topic)
                        .Build();

                    await _mqttClient.SubscribeAsync(subscribeOptions, stoppingToken);

                    _logger.LogInformation(
                        "Conectado ao broker MQTT e inscrito no tópico {Topic}.",
                        _options.Topic);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao conectar/assinar o broker MQTT.");
            }

            var delaySeconds = Math.Max(_options.ReconnectDelaySeconds, 1);
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_mqttClient is { IsConnected: true })
        {
            var mqttFactory = new MqttClientFactory();

            var disconnectOptions = mqttFactory
                .CreateClientDisconnectOptionsBuilder()
                .Build();

            await _mqttClient.DisconnectAsync(disconnectOptions, cancellationToken);
        }

        await base.StopAsync(cancellationToken);
    }

    private MqttClientOptions BuildClientOptions()
    {
        var builder = new MqttClientOptionsBuilder()
            .WithClientId(string.IsNullOrWhiteSpace(_options.ClientId)
                ? $"smartbin-web-{Guid.NewGuid():N}"
                : _options.ClientId)
            .WithTcpServer(_options.Host, _options.Port)
            .WithCleanSession();

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            builder = builder.WithCredentials(_options.Username, _options.Password);
        }

        if (_options.UseTls)
        {
            builder = builder.WithTlsOptions(options => { });
        }

        return builder.Build();
    }

    private async Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs args)
    {
        try
        {
            var payloadSequence = args.ApplicationMessage.Payload;

            var payload = payloadSequence.IsEmpty
                ? string.Empty
                : payloadSequence.IsSingleSegment
                    ? Encoding.UTF8.GetString(payloadSequence.FirstSpan)
                    : Encoding.UTF8.GetString(payloadSequence.ToArray());

            if (string.IsNullOrWhiteSpace(payload))
            {
                _logger.LogWarning(
                    "Mensagem MQTT vazia recebida no tópico {Topic}.",
                    args.ApplicationMessage.Topic);

                return;
            }

            _logger.LogInformation(
                "Mensagem MQTT recebida no tópico {Topic}: {Payload}",
                args.ApplicationMessage.Topic,
                payload);

            var message = JsonSerializer.Deserialize<MqttBinMeasurementMessage>(
                payload,
                _jsonOptions);

            if (message is null)
            {
                _logger.LogWarning(
                    "Não foi possível desserializar a mensagem MQTT: {Payload}",
                    payload);

                return;
            }

            using var scope = _scopeFactory.CreateScope();

            var ingestionService = scope.ServiceProvider
                .GetRequiredService<BinMeasurementIngestionService>();

            await ingestionService.IngestAsync(message, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar mensagem MQTT recebida.");
        }
    }
}