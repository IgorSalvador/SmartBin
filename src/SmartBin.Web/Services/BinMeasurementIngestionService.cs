using Microsoft.EntityFrameworkCore;
using SmartBin.Web.Data;
using SmartBin.Web.Domain;
using SmartBin.Web.Dtos;

namespace SmartBin.Web.Services;

public class BinMeasurementIngestionService
{
    private readonly SmartBinDbContext _dbContext;
    private readonly ILogger<BinMeasurementIngestionService> _logger;

    public BinMeasurementIngestionService(
        SmartBinDbContext dbContext,
        ILogger<BinMeasurementIngestionService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task IngestAsync(MqttBinMeasurementMessage message, CancellationToken cancellationToken)
    {
        Validate(message);

        var normalizedExternalId = message.BinId!.Trim().ToUpperInvariant();

        var smartBin = await _dbContext.SmartBins
            .FirstOrDefaultAsync(x => x.ExternalId == normalizedExternalId, cancellationToken);

        if (smartBin is null)
        {
            smartBin = new SmartBin.Web.Domain.SmartBin
            {
                Id = Guid.NewGuid(),
                ExternalId = normalizedExternalId,
                Name = $"Lixeira {normalizedExternalId}",
                Location = "Não informada",
                CreatedAtUtc = DateTime.UtcNow,
                IsActive = true
            };

            _dbContext.SmartBins.Add(smartBin);
            _logger.LogInformation("Lixeira {ExternalId} criada automaticamente a partir do MQTT.", normalizedExternalId);
        }

        var measurement = new BinMeasurement
        {
            Id = Guid.NewGuid(),
            SmartBin = smartBin,
            DistanceCm = message.DistanceCm,
            FillLevelPercent = message.FillLevelPercent,
            Status = BinStatusCalculator.Calculate(message.FillLevelPercent),
            MeasuredAtUtc = NormalizeTimestamp(message.Timestamp),
            ReceivedAtUtc = DateTime.UtcNow
        };

        _dbContext.BinMeasurements.Add(measurement);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Medição registrada para {ExternalId}: {FillLevelPercent}% - {Status}.",
            normalizedExternalId,
            measurement.FillLevelPercent,
            measurement.Status);
    }

    private static void Validate(MqttBinMeasurementMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.BinId))
        {
            throw new ArgumentException("O campo 'binId' é obrigatório.");
        }

        if (message.DistanceCm < 0)
        {
            throw new ArgumentException("O campo 'distanceCm' não pode ser negativo.");
        }

        if (message.FillLevelPercent < 0 || message.FillLevelPercent > 100)
        {
            throw new ArgumentException("O campo 'fillLevelPercent' deve estar entre 0 e 100.");
        }
    }

    private static DateTime NormalizeTimestamp(DateTime? timestamp)
    {
        if (timestamp is null || timestamp.Value == default)
        {
            return DateTime.UtcNow;
        }

        return timestamp.Value.Kind switch
        {
            DateTimeKind.Utc => timestamp.Value,
            DateTimeKind.Local => timestamp.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(timestamp.Value, DateTimeKind.Utc)
        };
    }
}
