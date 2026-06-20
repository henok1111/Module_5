using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Data;

namespace TmsApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(TmsDbContext context) : ControllerBase
{
    // ── TASK 1: Paginated Student List ───────────────────────────────────

    [HttpGet("students")]
    public async Task<IActionResult> GetPagedStudents(
        [FromQuery] int page = 1,       // which page? default = first page
        [FromQuery] int pageSize = 20,  // how many rows per page? default = 20
        CancellationToken cancellationToken = default)
    {
        // Safety guards
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        // Step 1: Count ALL students (so client knows total pages)
        // SQL: SELECT COUNT(*)::int4 FROM "Students"
        var totalCount = await context.Students
            .CountAsync(cancellationToken);

        // Step 2: Fetch ONLY this page's rows
        // SQL: SELECT ... FROM "Students" ORDER BY "Name" LIMIT 20 OFFSET 0
        var students = await context.Students
            .OrderBy(s => s.Name)                 // ← REQUIRED: stable sort
            .Skip((page - 1) * pageSize)          // ← skip previous pages
            .Take(pageSize)                       // ← take only this page
            .Select(s => new                      // ← only fetch columns we need
            {
                s.Id,
                s.Name,
                s.RegistrationNumber,
                s.GPA,
                s.IsActive
            })
            .ToListAsync(cancellationToken);      // ← SQL runs HERE

        // Step 3: Return data + pagination info
        return Ok(new
        {
            Page       = page,
            PageSize   = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize),
            Data       = students
        });
    }
}