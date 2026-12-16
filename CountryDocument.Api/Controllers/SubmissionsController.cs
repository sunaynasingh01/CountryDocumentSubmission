
using CountryDocument.Api.Data;
using CountryDocument.Api.DTOs;
using CountryDocument.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CountryDocument.Api.Storage;
using CountryDocument.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using System.Security.Cryptography;
using CountryDocument.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using System.Security.Cryptography;

namespace CountryDocument.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class SubmissionsController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;
    private readonly LocalDocumentStorage _documentStorage;

    public SubmissionsController(ApplicationDbContext dbContext,LocalDocumentStorage documentStorage)
    {
        _dbContext = dbContext;
        _documentStorage = documentStorage;
    }

    // Create a new draft submission
    [HttpPost]
    public async Task<IActionResult> CreateSubmission(
        [FromBody] CreateSubmissionRequest request)
    {
        var userId = User.GetUserId();

        // 1. Find the current user
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u =>
                u.Id == userId && u.IsActive);

        if (user == null)
            return Unauthorized("Invalid or inactive user.");

        // 2. Only Editors can create submissions
        if (user.Role != "Editor")
            return StatusCode(StatusCodes.Status403Forbidden, "You are not authorized to perform this action.");

        // 3. Validate the user's country
        if (user.CountryId != request.CountryId)
            return StatusCode(StatusCodes.Status403Forbidden, "You are not authorized to perform this action.");

        var country = await _dbContext.Countries
            .FirstOrDefaultAsync(c =>
                c.Id == request.CountryId && c.IsActive);

        if (country == null)
            return NotFound("Country not found or inactive.");

        // 4. Create a draft submission
        var submission = new Submission
        {
            Title = request.Title,
            CountryId = country.Id,
            CreatedByUserId = user.Id,
            Status = SubmissionStatus.Draft,
            CurrentVersionNumber = 0,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Submissions.Add(submission);
        _dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Submission = submission,
            Action = "Created",
            Description = $"Draft submission created: {submission.Title}",
            CreatedAtUtc = DateTime.UtcNow
        });
        // 5. Save to database
        await _dbContext.SaveChangesAsync();

        // 6. Return the created submission
        return StatusCode(201, new
        {
            submission.Id,
            submission.Title,
            submission.CountryId,
            CountryName = country.Name,
            submission.CreatedByUserId,
            CreatedBy = user.FullName,
            Status = submission.Status.ToString(),
            submission.CreatedAtUtc
        });
    }



    [HttpPost("{submissionId:int}/documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> UploadDocument(
        int submissionId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        // 1. Validate current user
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                cancellationToken);

        if (user == null)
            return Unauthorized("Invalid or inactive user.");

        if (user.Role != "Editor")
            return StatusCode(StatusCodes.Status403Forbidden, "You are not authorized to perform this action.");

        // 2. Find submission
        var submission = await _dbContext.Submissions
            .FirstOrDefaultAsync(
                s => s.Id == submissionId,
                cancellationToken);

        if (submission == null)
            return NotFound("Submission not found.");

        // 3. Check country-level authorization
        if (submission.CountryId != user.CountryId ||
            submission.CreatedByUserId != user.Id)
            return StatusCode(StatusCodes.Status403Forbidden, "You are not authorized to perform this action.");

        // 4. Allow uploads only in editable states
        if (submission.Status != SubmissionStatus.Draft &&
            submission.Status != SubmissionStatus.ChangesRequested)
        {
            return BadRequest(
                "Documents can only be uploaded for Draft or ChangesRequested submissions.");
        }

        if (file == null || file.Length == 0)
            return BadRequest("Please select a document.");

        // 5. Calculate next version
        var nextVersion = submission.CurrentVersionNumber + 1;

        string? storageKey = null;

        try
        {
            // 6. Save document locally and calculate SHA256 hash
            var storageResult = await _documentStorage.SaveAsync(file, cancellationToken);

            storageKey = storageResult.StorageKey;
            var fileHash = storageResult.FileHash;

            // 8. Create immutable snapshot
            var snapshot = new DocumentSnapShot
            {
                SubmissionId = submission.Id,
                VersionNumber = nextVersion,
                FileName = Path.GetFileName(file.FileName.Replace("\\", "/")),
                StorageKey = storageKey,
                ContentType = Path.GetExtension(file.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase) ? "application/pdf" : "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                FileSizeBytes = file.Length,
                UploadedByUserId = user.Id,
                UploadedAtUtc = DateTime.UtcNow,
                FileHash = fileHash
            };

            _dbContext.DocumentSnapShots.Add(snapshot);

            submission.CurrentVersionNumber = nextVersion;

            // 9. Audit the upload
            _dbContext.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id,
                SubmissionId = submission.Id,
                Action = "DocumentUploaded",
                Description = $"Uploaded document version {nextVersion}."
            });

            await _dbContext.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                Message = "Document uploaded successfully.",
                SubmissionId = submission.Id,
                SnapshotId = snapshot.Id,
                snapshot.VersionNumber,
                snapshot.FileName,
                snapshot.FileSizeBytes,
                snapshot.FileHash,
                snapshot.UploadedAtUtc
            });
        }
        catch (InvalidDataException ex)
        {
            if (storageKey != null) _documentStorage.Delete(storageKey);
            return BadRequest(ex.Message);
        }
        catch
        {
            // Remove the physical file if database persistence fails.
            if (storageKey != null)
                _documentStorage.Delete(storageKey);

            throw;
        }
    }


    [HttpPost("{submissionId:int}/submit")]
    public async Task<IActionResult> SubmitForReview(
        int submissionId,
        [FromBody] SubmitForReviewRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        // 1. Validate the current user
        var editor = await _dbContext.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                cancellationToken);

        if (editor == null)
            return Unauthorized("Invalid or inactive user.");

        // 2. Only Editors can submit
        if (editor.Role != "Editor")
            return StatusCode(StatusCodes.Status403Forbidden, "You are not authorized to perform this action.");

        // 3. Find the submission
        var submission = await _dbContext.Submissions
            .FirstOrDefaultAsync(
                s => s.Id == submissionId,
                cancellationToken);

        if (submission == null)
            return NotFound("Submission not found.");

        // 4. Verify country and ownership
        if (submission.CountryId != editor.CountryId ||
            submission.CreatedByUserId != editor.Id)
            return StatusCode(StatusCodes.Status403Forbidden, "You are not authorized to perform this action.");

        // 5. Allow submission only from editable states
        if (submission.Status != SubmissionStatus.Draft &&
            submission.Status != SubmissionStatus.ChangesRequested)
        {
            return BadRequest(
                "Only Draft or ChangesRequested submissions can be submitted.");
        }

        // 6. Verify that a document has been uploaded
        var latestSnapshot = await _dbContext.DocumentSnapShots
            .Where(d => d.SubmissionId == submissionId)
            .OrderByDescending(d => d.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestSnapshot == null)
            return BadRequest("Please upload a document before submitting.");

        // 7. Validate the selected Reviewer
        var reviewer = await _dbContext.Users
            .FirstOrDefaultAsync(
                u => u.Id == request.ReviewerId &&
                     u.IsActive &&
                     u.Role == "Reviewer" &&
                     u.CountryId == submission.CountryId,
                cancellationToken);

        if (reviewer == null)
            return BadRequest(
                "Selected Reviewer is invalid or does not belong to this country.");

        // 8. Assign Reviewer and update workflow status
        submission.AssignedReviewerId = reviewer.Id;
        submission.Status = SubmissionStatus.Submitted;
        submission.SubmittedAtUtc = DateTime.UtcNow;
        submission.ReviewComment = null;

        // Record the submitted document version
        submission.CurrentVersionNumber = latestSnapshot.VersionNumber;

        // 9. Record audit history
        _dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = editor.Id,
            SubmissionId = submission.Id,
            Action = "SubmittedForReview",
            Description =
                $"Submission sent to reviewer {reviewer.FullName}. " +
                $"Document version: {latestSnapshot.VersionNumber}.",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        // 10. Return response
        return Ok(new
        {
            Message = "Submission sent for review successfully.",
            SubmissionId = submission.Id,
            submission.Title,
            Status = submission.Status.ToString(),
            ReviewerId = reviewer.Id,
            ReviewerName = reviewer.FullName,
            DocumentVersion = latestSnapshot.VersionNumber,
            SubmittedAtUtc = submission.SubmittedAtUtc
        });
    }


    [HttpPost("{submissionId:int}/review")]
    public async Task<IActionResult> ReviewSubmission(
        int submissionId,
        [FromBody] ReviewSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        // 1. Validate the current user
        var reviewer = await _dbContext.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                cancellationToken);

        if (reviewer == null)
            return Unauthorized("Invalid or inactive user.");

        // 2. Only Reviewers can review
        if (reviewer.Role != "Reviewer")
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                "Only Country Reviewers can review submissions.");
        }

        // 3. Find the submission
        var submission = await _dbContext.Submissions
            .FirstOrDefaultAsync(
                s => s.Id == submissionId,
                cancellationToken);

        if (submission == null)
            return NotFound("Submission not found.");

        // 4. Verify assigned Reviewer and country
        if (submission.AssignedReviewerId != reviewer.Id ||
     submission.CountryId != reviewer.CountryId)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                "You are not the assigned Reviewer for this submission.");
        }

        // 5. Only Submitted documents can be reviewed
        if (submission.Status != SubmissionStatus.Submitted &&
            submission.Status != SubmissionStatus.UnderReview)
        {
            return BadRequest(
                "Only submitted documents can be reviewed.");
        }

        // 6. Get the latest document snapshot
        var latestSnapshot = await _dbContext.DocumentSnapShots
            .Where(d => d.SubmissionId == submissionId)
            .OrderByDescending(d => d.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestSnapshot == null)
            return BadRequest("No document snapshot found.");

        if (latestSnapshot.VersionNumber != submission.CurrentVersionNumber)
            return BadRequest("The latest document version is inconsistent.");

        // 7. Require a comment when returning for changes
        if (!request.IsApproved &&
            string.IsNullOrWhiteSpace(request.ReviewComment))
        {
            return BadRequest(
                "A review comment is required when returning a document.");
        }

        // 8. Update workflow status
        if (request.IsApproved)
        {
            submission.Status = SubmissionStatus.Approved;

            // Preserve the exact version approved by the Reviewer
            submission.ApprovedVersionNumber =
                latestSnapshot.VersionNumber;
        }
        else
        {
            submission.Status = SubmissionStatus.ChangesRequested;

            submission.ApprovedVersionNumber = null;
        }

        submission.ReviewComment = request.ReviewComment;
        submission.ReviewedAtUtc = DateTime.UtcNow;

        // 9. Record audit history
        _dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = reviewer.Id,
            SubmissionId = submission.Id,
            Action = request.IsApproved ? "Approved" : "ChangesRequested",
            Description = request.IsApproved
                ? $"Document version {latestSnapshot.VersionNumber} approved."
                : $"Changes requested: {request.ReviewComment}",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        // 10. Return result
        return Ok(new
        {
            Message = request.IsApproved
                ? "Document approved successfully."
                : "Document returned for changes.",
            SubmissionId = submission.Id,
            Status = submission.Status.ToString(),
            ReviewedBy = reviewer.FullName,
            ApprovedVersionNumber = submission.ApprovedVersionNumber,
            ReviewComment = submission.ReviewComment,
            ReviewedAtUtc = submission.ReviewedAtUtc
        });
    }



    // Complete Step 2: Country distribution
    [HttpPost("{submissionId:int}/distribute")]
    public async Task<IActionResult> CompleteDistribution(
        int submissionId,
        [FromBody] CompleteDistributionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        // 1. Validate current user
        var editor = await _dbContext.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                cancellationToken);

        if (editor == null)
            return Unauthorized("Invalid or inactive user.");

        // 2. Only Country Editors can distribute
        if (editor.Role != "Editor")
            return StatusCode(StatusCodes.Status403Forbidden, "You are not authorized to perform this action.");

        // 3. Find submission
        var submission = await _dbContext.Submissions
            .FirstOrDefaultAsync(
                s => s.Id == submissionId,
                cancellationToken);

        if (submission == null)
            return NotFound("Submission not found.");

        // 4. Verify country authorization
        if (submission.CountryId != editor.CountryId || submission.CreatedByUserId != editor.Id)
            return StatusCode(StatusCodes.Status403Forbidden, "You are not authorized to perform this action.");

        // 5. Distribution is allowed only after approval
        if (submission.Status != SubmissionStatus.Approved)
            return BadRequest(
                "Only approved submissions can be distributed.");

        // 6. Verify approved document version exists
        if (submission.ApprovedVersionNumber == null)
            return BadRequest(
                "No approved document version found.");

        // 7. Prevent duplicate distribution
        var existingDistribution = await _dbContext.Distributions
            .AnyAsync(
                d => d.SubmissionId == submissionId,
                cancellationToken);

        if (existingDistribution)
            return BadRequest(
                "This submission has already been distributed.");

        // 8. Validate recipient
        if (string.IsNullOrWhiteSpace(request.RecipientName))
            return BadRequest("Recipient name is required.");

        // 9. Record distribution
        var distribution = new Distribution
        {
            SubmissionId = submission.Id,
            RecipientName = request.RecipientName.Trim(),
            DistributedByUserId = editor.Id,
            DistributedAtUtc = DateTime.UtcNow,
            Status = "Completed"
        };

        _dbContext.Distributions.Add(distribution);

        submission.Status = SubmissionStatus.Distributed;

        // 10. Record audit history
        _dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = editor.Id,
            SubmissionId = submission.Id,
            Action = "Distributed",
            Description =
                $"Approved document version {submission.ApprovedVersionNumber} " +
                $"recorded as distributed to {request.RecipientName.Trim()}.",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            Message = "Distribution completed successfully.",
            SubmissionId = submission.Id,
            RecipientName = distribution.RecipientName,
            DistributedBy = editor.FullName,
            ApprovedVersionNumber = submission.ApprovedVersionNumber,
            Status = submission.Status.ToString(),
            distribution.DistributedAtUtc
        });
    }



    [HttpGet("{submissionId:int}")]
    public async Task<IActionResult> GetSubmission(int submissionId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var user = await _dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken);
        if (user == null) return Unauthorized();
        var submission = await _dbContext.Submissions.AsNoTracking().Include(s => s.Country).Include(s => s.DocumentSnapshots).SingleOrDefaultAsync(s => s.Id == submissionId, cancellationToken);
        if (submission == null) return NotFound("Submission not found.");
        var allowed = submission.CountryId == user.CountryId && (user.Role == "Editor" && submission.CreatedByUserId == user.Id || user.Role == "Reviewer" && submission.AssignedReviewerId == user.Id);
        if (!allowed) return StatusCode(403, "You are not authorized to view this submission.");
        return Ok(new { submission.Id, submission.Title, Country = submission.Country?.Name, Status = submission.Status.ToString(), submission.CurrentVersionNumber, submission.ApprovedVersionNumber, submission.AssignedReviewerId, submission.CreatedAtUtc, submission.SubmittedAtUtc, submission.ReviewedAtUtc, submission.ReviewComment, Snapshots = submission.DocumentSnapshots.OrderBy(x => x.VersionNumber).Select(x => new { x.Id, x.VersionNumber, x.FileName, x.ContentType, x.FileSizeBytes, x.FileHash, x.UploadedAtUtc }) });
    }

    [HttpGet("{submissionId:int}/documents/{snapshotId:int}/download")]
    public async Task<IActionResult> DownloadDocument(int submissionId, int snapshotId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var user = await _dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken);
        if (user == null) return Unauthorized();
        var snapshot = await _dbContext.DocumentSnapShots.Include(d => d.Submission).SingleOrDefaultAsync(d => d.Id == snapshotId && d.SubmissionId == submissionId, cancellationToken);
        if (snapshot == null || snapshot.Submission == null) return NotFound("Document snapshot not found.");
        var submission = snapshot.Submission;
        var allowed = submission.CountryId == user.CountryId && (user.Role == "Editor" && submission.CreatedByUserId == user.Id || user.Role == "Reviewer" && submission.AssignedReviewerId == user.Id);
        if (!allowed) return StatusCode(403, "You are not authorized to download this document.");
        var file = _documentStorage.OpenRead(snapshot.StorageKey);
        if (file == null) return NotFound("Stored document file was not found.");
        return File(file, string.IsNullOrWhiteSpace(snapshot.ContentType) ? "application/octet-stream" : snapshot.ContentType, snapshot.FileName);
    }

}
