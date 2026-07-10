using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Infrastructure.Data;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Enums;

namespace BaseWebApp.Api.Controllers.Tenant;

public record CreateProjectRequest(string Name, string? Description);
public record UpdateProjectRequest(string Name, string? Description, string Status);

[ApiController]
[Route("api/v1/projects")]
[Authorize(Policy = "TenantMember")]
public class ProjectsController : ControllerBase
{
    private readonly BaseWebAppDbContext _db;
    public ProjectsController(BaseWebAppDbContext db) => _db = db;
    
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var projects = await _db.Projects.AsNoTracking().ToListAsync();
        return Ok(projects);
    }
    
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id);
        if (project is null) return NotFound();
        return Ok(project);
    }
    
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProjectRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Project Name is required" });
            
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            Status = ProjectStatus.Active
        };
        
        _db.Projects.Add(project);
        await _db.SaveChangesAsync();
        
        return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
    }
    
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProjectRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Project Name is required" });

        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id);
        if (project is null) return NotFound();
        
        if (!Enum.TryParse<ProjectStatus>(request.Status, true, out var status))
            return BadRequest(new { message = "Invalid project status" });
            
        project.Name = request.Name;
        project.Description = request.Description;
        project.Status = status;
        
        await _db.SaveChangesAsync();
        return Ok(project);
    }
    
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id);
        if (project is null) return NotFound();
        
        _db.Projects.Remove(project);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
