using DanielProject.Application;
using DanielProject.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DanielProject.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _docs;

    public DocumentsController(IDocumentService docs) => _docs = docs;

    [HttpGet]
    public async Task<ActionResult<PagedResult<DocumentListItemDto>>> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? contentType = null, [FromQuery] string? tags = null)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);
        var data = await _docs.SearchAsync(GetUser(), search, page, pageSize, contentType, tags);
        return Ok(data);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DocumentDetailsDto>> Get(Guid id)
    {
        var doc = await _docs.GetAsync(GetUser(), id);
        if (doc == null) return NotFound();
        return Ok(doc);
    }

    private static readonly Dictionary<string, string> AllowedContentTypes = new()
    {
        ["pdf"] = "application/pdf",
        ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ["txt"] = "text/plain"
    };

    [HttpPost]
    [RequestSizeLimit(10_000_000)]
    public async Task<ActionResult<DocumentDetailsDto>> Create([FromForm] DocumentCreateDto input,[FromForm] IFormFile file)
    {
        if (string.IsNullOrWhiteSpace(input.Title)) return BadRequest(new ProblemDetails { Title = "Title is required" });
        if (file == null) return BadRequest(new ProblemDetails{ Title = "File is required" });

        if (!AllowedContentTypes.ContainsValue(file.ContentType))
            return BadRequest(new ProblemDetails{ Title = "Unsupported file type" });

        if (file.Length <= 0 || file.Length > 10_000_000)
            return BadRequest(new ProblemDetails{ Title = "File size must be > 0 and <= 10MB" });

        var accessType = Enum.TryParse<AccessType>(input.AccessType, true, out var at) ? at : AccessType.Public;

        var created = await _docs.CreateAsync(GetUser(), input.Title, input.Description, accessType, file.ContentType, file.FileName, file.Length, file.OpenReadStream());

        if (!string.IsNullOrWhiteSpace(input.Tags))
        {
            await _docs.UpdateAsync(GetUser(), created.Id, created.Title, created.Description, created.AccessType, input.Tags);
            created = (await _docs.GetAsync(GetUser(), created.Id)) ?? created;
        }

        return CreatedAtAction(nameof(Get), new { id = created.Id, version = "1.0" }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DocumentDetailsDto>> Update(Guid id, [FromBody] DocumentUpdateDto input)
    {
        if (string.IsNullOrWhiteSpace(input.Title)) return BadRequest(new ProblemDetails { Title = "Title is required" });
        var accessType = Enum.TryParse<AccessType>(input.AccessType, true, out var at) ? at : AccessType.Public;
        var updated = await _docs.UpdateAsync(GetUser(), id, input.Title, input.Description, accessType, input.Tags);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var ok = await _docs.DeleteAsync(GetUser(), id);
        if (!ok) return NotFound();
        return NoContent();
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var res = await _docs.OpenForDownloadAsync(GetUser(), id);
        if (res == null) return NotFound();
        var (stream, contentType, downloadName) = res.Value;
        return File(stream, contentType, downloadName, enableRangeProcessing: true);
    }

    [HttpPost("{id:guid}/share")]
    public async Task<ActionResult> Share(Guid id, [FromBody] ShareRequestDto input)
    {
        var perm = Enum.TryParse<SharePermission>(input.Permission, true, out var p) ? p : SharePermission.Read;
        var ok = await _docs.ShareAsync(GetUser(), id, input.Email, input.Role, perm);
        if (!ok) return NotFound();
        return Ok();
    }

    [HttpDelete("{id:guid}/share/{shareId:guid}")]
    public async Task<ActionResult> Unshare(Guid id, Guid shareId)
    {
        var ok = await _docs.UnshareAsync(GetUser(), id, shareId);
        if (!ok) return NotFound();
        return NoContent();
    }

    private CurrentUser GetUser()
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? "unknown";
        var email = User.FindFirst("email")?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Email)?.Value ?? "unknown@local";
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Viewer";
        return new CurrentUser(sub, email, role);
    }
}
