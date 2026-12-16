using System.Security.Claims;
using CountryDocument.Api.Controllers;
using CountryDocument.Api.Data;
using CountryDocument.Api.DTOs;
using CountryDocument.Api.Models;
using CountryDocument.Api.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CountryDocument.Api.Tests.Workflow;

public sealed class SubmissionWorkflowControllerTests : IDisposable
{
    private readonly ApplicationDbContext _db;
    private readonly LocalDocumentStorage _storage;
    private readonly string _tempPath;

    public SubmissionWorkflowControllerTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        _tempPath = Path.Combine(Path.GetTempPath(), "CountryDocumentTests", Guid.NewGuid().ToString("N"));
        _storage = new LocalDocumentStorage(new TestWebHostEnvironment(_tempPath));
        _db.Countries.AddRange(new Country { Id = 1, Name = "India", Code = "IN" }, new Country { Id = 2, Name = "Australia", Code = "AU" });
        _db.Users.AddRange(
            new User { Id = 1, FullName = "India Editor", Email = "ie@test.local", Role = "Editor", CountryId = 1, IsActive = true },
            new User { Id = 2, FullName = "India Reviewer", Email = "ir@test.local", Role = "Reviewer", CountryId = 1, IsActive = true },
            new User { Id = 3, FullName = "Australia Editor", Email = "ae@test.local", Role = "Editor", CountryId = 2, IsActive = true });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Editor_CanCreateSubmission_InOwnCountry()
    {
        var controller = CreateController(1);
        var result = await controller.CreateSubmission(new CreateSubmissionRequest { Title = "India decision", CountryId = 1 });
        Assert.IsType<ObjectResult>(result);
        Assert.Equal(201, ((ObjectResult)result).StatusCode);
        Assert.Single(_db.Submissions);
        Assert.Equal(1, _db.Submissions.Single().CreatedByUserId);
    }

    [Fact]
    public async Task Editor_CannotCreateSubmission_ForAnotherCountry()
    {
        var controller = CreateController(1);
        var result = await controller.CreateSubmission(new CreateSubmissionRequest { Title = "Wrong country", CountryId = 2 });
        Assert.Equal(403, ((ObjectResult)result).StatusCode);
        Assert.Empty(_db.Submissions);
    }

    [Fact]
    public async Task UnassignedReviewer_CannotApproveSubmission()
    {
        var submission = new Submission { Id = 10, Title = "Review me", CountryId = 1, CreatedByUserId = 1, AssignedReviewerId = 99, Status = SubmissionStatus.Submitted, CurrentVersionNumber = 1 };
        _db.Submissions.Add(submission);
        _db.DocumentSnapShots.Add(new DocumentSnapShot { Id = 10, SubmissionId = 10, VersionNumber = 1, FileName = "doc.pdf", StorageKey = "abc123", UploadedByUserId = 1, FileSizeBytes = 100 });
        await _db.SaveChangesAsync();
        var controller = CreateController(2);
        var result = await controller.ReviewSubmission(10, new ReviewSubmissionRequest { IsApproved = true, ReviewComment = "Approved" }, CancellationToken.None);
        Assert.Equal(403, ((ObjectResult)result).StatusCode);
        Assert.Equal(SubmissionStatus.Submitted, (await _db.Submissions.FindAsync(10))!.Status);
    }

    [Fact]
    public async Task AssignedReviewer_CanApprove_AndApprovedVersionIsRecorded()
    {
        var submission = new Submission { Id = 11, Title = "Review me", CountryId = 1, CreatedByUserId = 1, AssignedReviewerId = 2, Status = SubmissionStatus.Submitted, CurrentVersionNumber = 2 };
        _db.Submissions.Add(submission);
        _db.DocumentSnapShots.Add(new DocumentSnapShot { Id = 11, SubmissionId = 11, VersionNumber = 2, FileName = "doc-v2.pdf", StorageKey = "abc124", UploadedByUserId = 1, FileSizeBytes = 100 });
        await _db.SaveChangesAsync();
        var controller = CreateController(2);
        var result = await controller.ReviewSubmission(11, new ReviewSubmissionRequest { IsApproved = true, ReviewComment = "Looks good" }, CancellationToken.None);
        Assert.IsType<OkObjectResult>(result);
        var saved = await _db.Submissions.FindAsync(11);
        Assert.Equal(SubmissionStatus.Approved, saved!.Status);
        Assert.Equal(2, saved.ApprovedVersionNumber);
    }

    [Fact]
    public async Task Reviewer_CannotReviewSubmissionFromAnotherCountry()
    {
        _db.Submissions.Add(new Submission { Id = 12, Title = "Australia", CountryId = 2, CreatedByUserId = 3, AssignedReviewerId = 2, Status = SubmissionStatus.Submitted, CurrentVersionNumber = 1 });
        await _db.SaveChangesAsync();
        var controller = CreateController(2);
        var result = await controller.ReviewSubmission(12, new ReviewSubmissionRequest { IsApproved = true, ReviewComment = "No" }, CancellationToken.None);
        Assert.Equal(403, ((ObjectResult)result).StatusCode);
    }

    private SubmissionsController CreateController(int userId)
    {
        var controller = new SubmissionsController(_db, _storage);
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }, "UnitTest");
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } };
        return controller;
    }

    public void Dispose()
    {
        _db.Dispose();
        if (Directory.Exists(_tempPath)) Directory.Delete(_tempPath, true);
    }

    private sealed class TestWebHostEnvironment(string contentRoot) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "CountryDocument.Api.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
        public string WebRootPath { get; set; } = contentRoot;
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
