using DevicesApp.Data;
using Microsoft.AspNetCore.Mvc;

namespace DevicesApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsApiController : ControllerBase
{
    // GET /api/reportsapi/GetClientsReport
    [HttpGet("GetClientsReport")]
    public IActionResult GetClientsReport()
    {
        var report = ReportStore.GetClientsReport();
        return Ok(report);
    }
        // GET /api/reportsapi/GetDevicesReport
    [HttpGet("GetDevicesReport")]
    public IActionResult GetDevicesReport()
    {
        var report = ReportStore.GetDevicesReport();
        return Ok(report);
    }

    // GET /api/reportsapi/GetDashboardSummary
    [HttpGet("GetDashboardSummary")]
    public IActionResult GetDashboardSummary()
    {
        var summary = ReportStore.GetDashboardSummary();
        return Ok(summary);
    }
}