using CountryDocument.Api.Authorization;
using CountryDocument.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CountryDocument.Api.Controllers;
[ApiController,Route("api/[controller]"),Authorize]
public sealed class CountriesController(ApplicationDbContext db):ControllerBase
{
 [HttpGet] public async Task<IActionResult> GetCountries(CancellationToken ct) { var uid=User.GetUserId(); var user=await db.Users.AsNoTracking().SingleOrDefaultAsync(u=>u.Id==uid && u.IsActive,ct); if(user==null)return Unauthorized(); var countries=await db.Countries.AsNoTracking().Where(c=>c.Id==user.CountryId && c.IsActive).Select(c=>new{c.Id,c.Name,c.Code,c.IsActive}).ToListAsync(ct); return Ok(countries); }
}
