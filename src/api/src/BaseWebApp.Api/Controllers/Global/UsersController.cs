using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Infrastructure.Data;
using System.Linq;
using System.Threading.Tasks;

namespace BaseWebApp.Api.Controllers.Global;

[ApiController]
[Route("api/v1/users")]
[Authorize(Policy = "PlatformAdmin")]
public class UsersController : ControllerBase
{
    private readonly BaseWebAppDbContext _db;
    public UsersController(BaseWebAppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        // Get all user accounts who are not active platform admins
        var adminPersonIds = await _db.PlatformAdmins
            .Where(pa => pa.Status == Domain.Enums.PlatformAdminStatus.Active)
            .Select(pa => pa.PersonId)
            .ToListAsync();

        var users = await _db.UserAccounts
            .IgnoreQueryFilters()
            .Include(u => u.Person)
            .Where(u => !adminPersonIds.Contains(u.PersonId))
            .ToListAsync();
            
        return Ok(users.Select(u => new {
            id = u.Id,
            username = u.Username,
            email = u.Email,
            firstName = u.Person?.FirstName,
            lastName = u.Person?.LastName
        }));
    }
}
