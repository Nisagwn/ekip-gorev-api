using EkipGorevApi.Contracts;
using EkipGorevApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace EkipGorevApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(WorkloadReportService workloadReport) : ControllerBase
{
    [HttpGet("workload")]
    public Task<List<WorkloadResponse>> GetWorkload() => workloadReport.GetAsync();
}
