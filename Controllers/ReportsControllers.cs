using System.Runtime.CompilerServices;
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


    // ── TASK 2: Top 5 Courses by Enrollment Count ────────────────────────

[HttpGet("top-courses")]
public async Task<IActionResult> GetTopCourses(
    CancellationToken cancellationToken = default)
{
    // We start from Courses — not Enrollments
    // Because we want course info (Title, Code) in the result
    var topCourses = await context.Courses
        .Select(c => new
        {
            c.Title,
            c.Code,
            EnrollmentCount = c.Enrollments.Count
            // ↑ This line is the key
            // c.Enrollments is the navigation property on Course
            // .Count tells EF Core: "count related enrollments for this course"
            // EF Core translates this to SQL COUNT — never loads data into memory
        })
        .OrderByDescending(x => x.EnrollmentCount)
        // ↑ highest enrollment count comes first
        .Take(1)
        // ↑ only return top 5
        .ToListAsync(cancellationToken);
        // ↑ SQL runs HERE — not before this line

    return Ok(topCourses);
}


[HttpGet("enrolledStudent")]
public async Task<IActionResult>  GetStudent(CancellationToken cancellationToken = default)
    {
        var Studentss=await context.Students.Select(s=>new
        {
            s.Name,
            s.Id,
            s.RegistrationNumber,
            s.GPA,
            EnrollementStudent=s.Enrollments.Count
        })
        .OrderByDescending(d => d.EnrollementStudent).Take(5).ToListAsync(cancellationToken);

        return Ok(Studentss);

    }
}
