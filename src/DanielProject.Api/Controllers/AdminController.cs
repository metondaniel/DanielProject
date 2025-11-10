using DanielProject.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DanielProject.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin")]
public class AdminController : ControllerBase
{
    private readonly IUsersProvider _users;
    public AdminController(IUsersProvider users) => _users = users;

    [HttpGet("users")]
    [Authorize(Policy = "Admin")]
    public ActionResult<IEnumerable<object>> Users()
    {
        return Ok(_users.GetUsers().Select(u => new { u.Sub, u.Email, u.Role }));
    }
}
