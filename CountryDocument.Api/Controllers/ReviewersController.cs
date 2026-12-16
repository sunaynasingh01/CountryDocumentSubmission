using CountryDocument.Api.Authorization;
using CountryDocument.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CountryDocument.Api.Controllers;
[ApiController,Route("api/countries/{countryId:int}/reviewers"),Authorize]
public sealed class ReviewersController(ApplicationDbContext db):ControllerBase
{
 [HttpGet] public async Task<IActionResult> GetReviewers(int countryId,CancellationToken ct) { var uid=User.GetUserId(); var user=await db.Users.AsNoTracking().SingleOrDefaultAsync(u=>u.Id==uid && u.IsActive,ct); if(user==null)return Unauthorized(); if(user.CountryId!=countryId)return StatusCode(403,"You cannot list reviewers outside your country."); var active=await db.Countries.AnyAsync(c=>c.Id==countryId && c.IsActive,ct); if(!active)return NotFound("Country not found or inactive."); var list=await db.Users.AsNoTracking().Where(u=>u.CountryId==countryId && u.Role=="Reviewer" && u.IsActive).Select(u=>new{u.Id,u.FullName,u.CountryId}).ToListAsync(ct); return Ok(list); }
}
