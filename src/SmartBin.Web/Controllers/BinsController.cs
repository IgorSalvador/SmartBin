using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBin.Web.Data;
using SmartBin.Web.Dtos;

namespace SmartBin.Web.Controllers;

[ApiController]
[Route("api/bins")]
public class BinsController : ControllerBase
{
    private readonly SmartBinDbContext _dbContext;

    public BinsController(SmartBinDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SmartBinDto>>> GetAll(CancellationToken cancellationToken)
    {
        var bins = await _dbContext.SmartBins
            .AsNoTracking()
            .OrderBy(x => x.ExternalId)
            .Select(x => new SmartBinDto
            {
                Id = x.Id,
                ExternalId = x.ExternalId,
                Name = x.Name,
                Location = x.Location,
                IsActive = x.IsActive,
                CreatedAtUtc = x.CreatedAtUtc,
                CurrentMeasurement = x.Measurements
                    .OrderByDescending(m => m.MeasuredAtUtc)
                    .Select(m => new MeasurementDto
                    {
                        Id = m.Id,
                        BinId = x.ExternalId,
                        DistanceCm = m.DistanceCm,
                        FillLevelPercent = m.FillLevelPercent,
                        Status = m.Status,
                        MeasuredAtUtc = m.MeasuredAtUtc,
                        ReceivedAtUtc = m.ReceivedAtUtc
                    })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return Ok(bins);
    }

    [HttpGet("{externalId}")]
    public async Task<ActionResult<SmartBinDto>> GetByExternalId(string externalId, CancellationToken cancellationToken)
    {
        var normalizedExternalId = externalId.Trim().ToUpperInvariant();

        var smartBin = await _dbContext.SmartBins
            .AsNoTracking()
            .Where(x => x.ExternalId == normalizedExternalId)
            .Select(x => new SmartBinDto
            {
                Id = x.Id,
                ExternalId = x.ExternalId,
                Name = x.Name,
                Location = x.Location,
                IsActive = x.IsActive,
                CreatedAtUtc = x.CreatedAtUtc,
                CurrentMeasurement = x.Measurements
                    .OrderByDescending(m => m.MeasuredAtUtc)
                    .Select(m => new MeasurementDto
                    {
                        Id = m.Id,
                        BinId = x.ExternalId,
                        DistanceCm = m.DistanceCm,
                        FillLevelPercent = m.FillLevelPercent,
                        Status = m.Status,
                        MeasuredAtUtc = m.MeasuredAtUtc,
                        ReceivedAtUtc = m.ReceivedAtUtc
                    })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (smartBin is null)
        {
            return NotFound(new { message = $"Lixeira '{normalizedExternalId}' não encontrada." });
        }

        return Ok(smartBin);
    }

    [HttpPost]
    public async Task<ActionResult<SmartBinDto>> Create(CreateSmartBinRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ExternalId))
        {
            return BadRequest(new { message = "O campo externalId é obrigatório." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "O campo name é obrigatório." });
        }

        var normalizedExternalId = request.ExternalId.Trim().ToUpperInvariant();

        var alreadyExists = await _dbContext.SmartBins
            .AnyAsync(x => x.ExternalId == normalizedExternalId, cancellationToken);

        if (alreadyExists)
        {
            return Conflict(new { message = $"Lixeira '{normalizedExternalId}' já cadastrada." });
        }

        var smartBin = new SmartBin.Web.Domain.SmartBin
        {
            Id = Guid.NewGuid(),
            ExternalId = normalizedExternalId,
            Name = request.Name.Trim(),
            Location = request.Location,
            CreatedAtUtc = DateTime.UtcNow,
            IsActive = true
        };

        _dbContext.SmartBins.Add(smartBin);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new SmartBinDto
        {
            Id = smartBin.Id,
            ExternalId = smartBin.ExternalId,
            Name = smartBin.Name,
            Location = smartBin.Location,
            IsActive = smartBin.IsActive,
            CreatedAtUtc = smartBin.CreatedAtUtc
        };

        return CreatedAtAction(nameof(GetByExternalId), new { externalId = smartBin.ExternalId }, dto);
    }

    [HttpGet("{externalId}/current-status")]
    public async Task<ActionResult<MeasurementDto>> GetCurrentStatus(string externalId, CancellationToken cancellationToken)
    {
        var normalizedExternalId = externalId.Trim().ToUpperInvariant();

        var measurement = await _dbContext.BinMeasurements
            .AsNoTracking()
            .Where(x => x.SmartBin.ExternalId == normalizedExternalId)
            .OrderByDescending(x => x.MeasuredAtUtc)
            .Select(x => new MeasurementDto
            {
                Id = x.Id,
                BinId = x.SmartBin.ExternalId,
                DistanceCm = x.DistanceCm,
                FillLevelPercent = x.FillLevelPercent,
                Status = x.Status,
                MeasuredAtUtc = x.MeasuredAtUtc,
                ReceivedAtUtc = x.ReceivedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (measurement is null)
        {
            return NotFound(new { message = $"Nenhuma medição encontrada para a lixeira '{normalizedExternalId}'." });
        }

        return Ok(measurement);
    }

    [HttpGet("{externalId}/measurements")]
    public async Task<ActionResult<IReadOnlyList<MeasurementDto>>> GetMeasurements(
        string externalId,
        [FromQuery] int take = 100,
        CancellationToken cancellationToken = default)
    {
        var normalizedExternalId = externalId.Trim().ToUpperInvariant();
        var safeTake = Math.Clamp(take, 1, 500);

        var measurements = await _dbContext.BinMeasurements
            .AsNoTracking()
            .Where(x => x.SmartBin.ExternalId == normalizedExternalId)
            .OrderByDescending(x => x.MeasuredAtUtc)
            .Take(safeTake)
            .Select(x => new MeasurementDto
            {
                Id = x.Id,
                BinId = x.SmartBin.ExternalId,
                DistanceCm = x.DistanceCm,
                FillLevelPercent = x.FillLevelPercent,
                Status = x.Status,
                MeasuredAtUtc = x.MeasuredAtUtc,
                ReceivedAtUtc = x.ReceivedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(measurements);
    }
}
