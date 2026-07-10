using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Api.Controllers.Tenant;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Interfaces;
using BaseWebApp.Domain.Enums;
using BaseWebApp.Infrastructure.Data;
using Xunit;

namespace BaseWebApp.UnitTests;

public class ProjectTests
{
    private class FakeTenantContext : ITenantContext
    {
        public Guid? TenantId { get; set; }
        public void SetTenantId(Guid tenantId) => TenantId = tenantId;
    }

    private (BaseWebAppDbContext db, FakeTenantContext tenantContext) CreateDbContextWithTenantContext()
    {
        var options = new DbContextOptionsBuilder<BaseWebAppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var tenantContext = new FakeTenantContext();
        var db = new BaseWebAppDbContext(options, tenantContext);
        return (db, tenantContext);
    }

    [Fact]
    public async Task GetAll_ShouldOnlyReturnProjectsForActiveTenant()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        // Add projects under Tenant A
        tenantContext.TenantId = tenantA;
        var projectA = new Project { Id = Guid.NewGuid(), Name = "Project A", Status = ProjectStatus.Active };
        db.Projects.Add(projectA);
        await db.SaveChangesAsync();

        // Add projects under Tenant B
        tenantContext.TenantId = tenantB;
        var projectB = new Project { Id = Guid.NewGuid(), Name = "Project B", Status = ProjectStatus.Active };
        db.Projects.Add(projectB);
        await db.SaveChangesAsync();

        // Act: Set tenant to Tenant A and fetch
        tenantContext.TenantId = tenantA;
        var controller = new ProjectsController(db);
        var result = await controller.GetAll();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var projects = Assert.IsAssignableFrom<IEnumerable<Project>>(okResult.Value);
        Assert.Single(projects);
        Assert.Equal(projectA.Id, projects.First().Id);
        Assert.Equal("Project A", projects.First().Name);
    }

    [Fact]
    public async Task GetById_ShouldReturnProject_WhenBelongsToActiveTenant()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantId = Guid.NewGuid();
        tenantContext.TenantId = tenantId;

        var project = new Project { Id = Guid.NewGuid(), Name = "My Project", Status = ProjectStatus.Active };
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        var controller = new ProjectsController(db);

        // Act
        var result = await controller.GetById(project.Id);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnedProject = Assert.IsType<Project>(okResult.Value);
        Assert.Equal(project.Id, returnedProject.Id);
    }

    [Fact]
    public async Task GetById_ShouldReturnNotFound_WhenBelongsToDifferentTenant()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        tenantContext.TenantId = tenantA;
        var project = new Project { Id = Guid.NewGuid(), Name = "Tenant A Project", Status = ProjectStatus.Active };
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        // Switch to Tenant B
        tenantContext.TenantId = tenantB;
        var controller = new ProjectsController(db);

        // Act
        var result = await controller.GetById(project.Id);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_ShouldAutomaticallySetTenantId()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantId = Guid.NewGuid();
        tenantContext.TenantId = tenantId;

        var controller = new ProjectsController(db);
        var request = new CreateProjectRequest("New Project", "A description of the new project");

        // Act
        var result = await controller.Create(request);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result);
        var createdProject = Assert.IsType<Project>(createdResult.Value);
        Assert.Equal("New Project", createdProject.Name);
        Assert.Equal("A description of the new project", createdProject.Description);
        Assert.Equal(tenantId, createdProject.TenantId);
        Assert.Equal(ProjectStatus.Active, createdProject.Status);

        // Verify it was actually saved in DB
        var dbProject = await db.Projects.FirstOrDefaultAsync(p => p.Id == createdProject.Id);
        Assert.NotNull(dbProject);
        Assert.Equal(tenantId, dbProject.TenantId);
    }

    [Fact]
    public async Task Create_ShouldReturnBadRequest_WhenNameIsEmpty()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        tenantContext.TenantId = Guid.NewGuid();

        var controller = new ProjectsController(db);
        var request = new CreateProjectRequest("", "Description");

        // Act
        var result = await controller.Create(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        var type = badRequestResult.Value!.GetType();
        var messageProp = type.GetProperty("message")?.GetValue(badRequestResult.Value) as string;
        Assert.Equal("Project Name is required", messageProp);
    }

    [Fact]
    public async Task Update_ShouldOnlyWorkForActiveTenantProject()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        tenantContext.TenantId = tenantA;
        var project = new Project { Id = Guid.NewGuid(), Name = "Tenant A Project", Status = ProjectStatus.Active };
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        // Switch to Tenant B (unauthorized for Project A)
        tenantContext.TenantId = tenantB;
        var controller = new ProjectsController(db);
        var request = new UpdateProjectRequest("Updated Name", "Updated Desc", "Archived");

        // Act & Assert: Should be NotFound when trying to update Tenant A's project as Tenant B
        var result1 = await controller.Update(project.Id, request);
        Assert.IsType<NotFoundResult>(result1);

        // Switch back to Tenant A
        tenantContext.TenantId = tenantA;
        var result2 = await controller.Update(project.Id, request);

        // Assert: Should succeed when trying to update Tenant A's project as Tenant A
        var okResult = Assert.IsType<OkObjectResult>(result2);
        var updatedProject = Assert.IsType<Project>(okResult.Value);
        Assert.Equal("Updated Name", updatedProject.Name);
        Assert.Equal("Updated Desc", updatedProject.Description);
        Assert.Equal(ProjectStatus.Archived, updatedProject.Status);

        // Verify DB update
        var dbProject = await db.Projects.FirstOrDefaultAsync(p => p.Id == project.Id);
        Assert.NotNull(dbProject);
        Assert.Equal("Updated Name", dbProject.Name);
        Assert.Equal(ProjectStatus.Archived, dbProject.Status);
    }

    [Fact]
    public async Task Update_ShouldReturnBadRequest_WhenStatusIsInvalid()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantId = Guid.NewGuid();
        tenantContext.TenantId = tenantId;

        var project = new Project { Id = Guid.NewGuid(), Name = "Test Project", Status = ProjectStatus.Active };
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        var controller = new ProjectsController(db);
        var request = new UpdateProjectRequest("Name", "Desc", "InvalidStatusName");

        // Act
        var result = await controller.Update(project.Id, request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        var type = badRequestResult.Value!.GetType();
        var messageProp = type.GetProperty("message")?.GetValue(badRequestResult.Value) as string;
        Assert.Equal("Invalid project status", messageProp);
    }

    [Fact]
    public async Task Delete_ShouldOnlyWorkForActiveTenantProject()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        tenantContext.TenantId = tenantA;
        var project = new Project { Id = Guid.NewGuid(), Name = "Tenant A Project", Status = ProjectStatus.Active };
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        // Switch to Tenant B (unauthorized for Project A)
        tenantContext.TenantId = tenantB;
        var controller = new ProjectsController(db);

        // Act & Assert: Should be NotFound when trying to delete Tenant A's project as Tenant B
        var result1 = await controller.Delete(project.Id);
        Assert.IsType<NotFoundResult>(result1);

        // Switch back to Tenant A
        tenantContext.TenantId = tenantA;
        var result2 = await controller.Delete(project.Id);

        // Assert: Should succeed when trying to delete Tenant A's project as Tenant A
        Assert.IsType<NoContentResult>(result2);

        // Verify DB deletion
        var dbProject = await db.Projects.FirstOrDefaultAsync(p => p.Id == project.Id);
        Assert.Null(dbProject);
    }
}
