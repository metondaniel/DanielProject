using DanielProject.Infrastructure.Persistence;
using DanielProject.Application;
using DanielProject.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DanielProject.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/audit")]
[Authorize(Policy = "Admin")]
public class AuditController : ControllerBase
{
    private readonly AppDbContext _db;
    public AuditController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<PagedResult<AuditLog>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var total = await _db.AuditLogs.CountAsync();
        var items = await _db.AuditLogs.OrderByDescending(x => x.Timestamp).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return Ok(new PagedResult<AuditLog> { Page = page, PageSize = pageSize, Total = total, Items = items });
    }
}
