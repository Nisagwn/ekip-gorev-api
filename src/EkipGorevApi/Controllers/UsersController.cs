using EkipGorevApi.Contracts;
using EkipGorevApi.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EkipGorevApi.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<List<UserResponse>> GetAll() =>
        await db.Users.OrderBy(u => u.Id).Select(u => new UserResponse(u.Id, u.Name, u.Role)).ToListAsync();
}
