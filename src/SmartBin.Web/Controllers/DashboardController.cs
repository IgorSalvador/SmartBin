using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBin.Web.Data;
using SmartBin.Web.Domain;
using SmartBin.Web.Dtos;

namespace SmartBin.Web.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly SmartBinDbContext _dbContext;

    public DashboardController(SmartBinDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken cancellationToken)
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

        var latestMeasurements = bins
            .Where(x => x.CurrentMeasurement is not null)
            .Select(x => x.CurrentMeasurement!)
            .ToList();

        var summary = new DashboardSummaryDto
        {
            TotalBins = bins.Count,
            NormalBins = latestMeasurements.Count(x => x.Status == BinStatus.Normal),
            AlertBins = latestMeasurements.Count(x => x.Status == BinStatus.Alert),
            CriticalBins = latestMeasurements.Count(x => x.Status == BinStatus.Critical),
            LastMeasurement = latestMeasurements
                .OrderByDescending(x => x.MeasuredAtUtc)
                .FirstOrDefault(),
            Bins = bins
        };

        return Ok(summary);
    }
}
