using Microsoft.AspNetCore.Mvc;
using SmartBin.Web.Data;

namespace SmartBin.Web.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    private readonly SmartBinDbContext _dbContext;

    public HealthController(SmartBinDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);

        return Ok(new
        {
            status = "Healthy",
            database = canConnect ? "Connected" : "Disconnected",
            timestampUtc = DateTime.UtcNow
        });
    }
}
