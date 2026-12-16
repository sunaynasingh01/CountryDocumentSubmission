using CountryDocument.Api.Authorization;
using CountryDocument.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CountryDocument.Api.Controllers;
[ApiController, Route("api/[controller]"), Authorize]
public sealed class AuditController(ApplicationDbContext context) : ControllerBase
{
 [HttpGet("submissions/{submissionId:int}")]
 public async Task<IActionResult> GetSubmissionAuditHistory(int submissionId,CancellationToken ct)
 {
  var userId=User.GetUserId(); var user=await context.Users.AsNoTracking().SingleOrDefaultAsync(u=>u.Id==userId && u.IsActive,ct); if(user==null)return Unauthorized();
  var submission=await context.Submissions.AsNoTracking().SingleOrDefaultAsync(s=>s.Id==submissionId,ct); if(submission==null)return NotFound("Submission not found.");
  var allowed=submission.CountryId==user.CountryId && (user.Role=="Editor" && submission.CreatedByUserId==user.Id || user.Role=="Reviewer" && submission.AssignedReviewerId==user.Id); if(!allowed)return StatusCode(403,"You are not authorized to view this audit history.");
  var rows=await context.AuditLogs.AsNoTracking().Where(a=>a.SubmissionId==submissionId).OrderBy(a=>a.CreatedAtUtc).ThenBy(a=>a.Id).Select(a=>new {a.Id,a.SubmissionId,a.UserId,UserName=a.User==null?"Unknown":a.User.FullName,a.Action,a.Description,a.CreatedAtUtc}).ToListAsync(ct); return Ok(rows);
 }
}
