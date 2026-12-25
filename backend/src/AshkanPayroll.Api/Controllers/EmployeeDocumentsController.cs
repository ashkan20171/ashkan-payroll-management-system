using System.Security.Claims;
using System.Security.Cryptography;
using AshkanPayroll.Api;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

[ApiController]
[Route("api/v1/employees/{employeeId:guid}/documents")]
[Authorize(Roles = "SystemAdmin,HR")]
public sealed class EmployeeDocumentsController(PayrollDbContext db, IConfiguration configuration, IWebHostEnvironment environment) : ControllerBase
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private static readonly Dictionary<string, (string Mime, byte[] Signature)> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = ("application/pdf", "%PDF-"u8.ToArray()),
        [".png"] = ("image/png", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
        [".jpg"] = ("image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF }),
        [".jpeg"] = ("image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF })
    };

    [HttpGet]
    public async Task<IActionResult> List(Guid employeeId, CancellationToken ct)
    {
        if (!await DepartmentScope.CanAccessAsync(employeeId, User, db, ct)) return Forbid();
        var items = await db.EmployeeDocuments.AsNoTracking().Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.UploadedAtUtc)
            .Select(x => new { x.Id, x.OriginalFileName, x.ContentType, x.SizeBytes, x.Category, x.Description, x.UploadedBy, x.UploadedAtUtc, x.Sha256 })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost]
    [RequestSizeLimit(MaxFileBytes + 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(Guid employeeId, IFormFile file, [FromForm] string category, [FromForm] string? description, CancellationToken ct)
    {
        if (!await DepartmentScope.CanAccessAsync(employeeId, User, db, ct)) return Forbid();
        if (file is null || file.Length == 0 || file.Length > MaxFileBytes) return BadRequest(new { message = "File is required and must be 10 MB or smaller." });
        if (string.IsNullOrWhiteSpace(category) || category.Length > 40) return BadRequest(new { message = "A valid document category is required." });
        if (description?.Length > 500) return BadRequest(new { message = "Description must be 500 characters or fewer." });
        var extension = Path.GetExtension(Path.GetFileName(file.FileName));
        if (!Allowed.TryGetValue(extension, out var type) || !string.Equals(file.ContentType, type.Mime, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Only PDF, PNG and JPEG files are accepted." });
        await using var input = file.OpenReadStream();
        var header = new byte[type.Signature.Length];
        var read = await input.ReadAsync(header, ct);
        if (read != header.Length || !header.SequenceEqual(type.Signature)) return BadRequest(new { message = "File content does not match its declared type." });
        input.Position = 0;
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(input, ct));
        input.Position = 0;
        var storageName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var configured = configuration["DocumentStorage:RootPath"];
        var storageRoot = Path.GetFullPath(configured ?? Path.Combine(environment.ContentRootPath, "App_Data", "employee-documents"));
        Directory.CreateDirectory(storageRoot);
        var destination = Path.Combine(storageRoot, storageName);
        await using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.WriteThrough))
            await input.CopyToAsync(output, ct);
        var document = new EmployeeDocument { EmployeeId = employeeId, OriginalFileName = Path.GetFileName(file.FileName), StorageFileName = storageName,
            ContentType = type.Mime, SizeBytes = file.Length, Sha256 = hash, Category = category.Trim(), Description = description?.Trim(),
            UploadedBy = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "unknown" };
        db.EmployeeDocuments.Add(document);
        db.AuditLogs.Add(new AuditLog { Actor = document.UploadedBy, Action = "EmployeeDocumentUploaded", EntityName = "EmployeeDocument", EntityId = document.Id.ToString(), Details = $"EmployeeId={employeeId}; Category={document.Category}; SHA256={hash}" });
        try { await db.SaveChangesAsync(ct); }
        catch { System.IO.File.Delete(destination); throw; }
        return CreatedAtAction(nameof(List), new { employeeId }, new { document.Id, document.OriginalFileName, document.ContentType, document.SizeBytes, document.Category, document.UploadedAtUtc, document.Sha256 });
    }

    [HttpGet("{documentId:guid}/download")]
    public async Task<IActionResult> Download(Guid employeeId, Guid documentId, CancellationToken ct)
    {
        if (!await DepartmentScope.CanAccessAsync(employeeId, User, db, ct)) return Forbid();
        var doc = await db.EmployeeDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == documentId && x.EmployeeId == employeeId, ct);
        if (doc is null) return NotFound();
        var configured = configuration["DocumentStorage:RootPath"];
        var storageRoot = Path.GetFullPath(configured ?? Path.Combine(environment.ContentRootPath, "App_Data", "employee-documents"));
        var path = Path.GetFullPath(Path.Combine(storageRoot, doc.StorageFileName));
        if (!path.StartsWith(storageRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, doc.ContentType, doc.OriginalFileName, enableRangeProcessing: true);
    }
}
