using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using TaskFlow.Web.Controllers;
using TaskFlow.Web.Data;
using TaskFlow.Web.Models;
using Xunit;

public class TasksControllerTest
{
    [Fact]
    public async Task DetailsTest()
    {
        using var db = TestHelpers.InMemoryDb(nameof(DetailsTest));

        var u1 = new AppUser { Id = "user1", UserName = "user1", FullName = "User One" };
        var u2 = new AppUser { Id = "user2", UserName = "user2", FullName = "User Two" };

        var p1 = new Project { Id = 1, Name = "P1", Description = "Project 1" };

        db.AddRange(u1, u2, p1);
        await db.SaveChangesAsync();

        var t1 = new TaskItem
        {
            Id = 1,
            Title = "Task 1",
            Status = "In Progress",
            AssignedToId = u2.Id,
            SubmittedById = u2.Id,
            ProjectId = p1.Id
        };

        db.Items.Add(t1);
        await db.SaveChangesAsync();

        var userManager = TestHelpers.MockUserManager(new List<AppUser> { u1, u2 });
        var tasksController = new TasksController(
            db,
            TestHelpers.MockEnv(Path.GetTempPath()),
            userManager
        );

        TestHelpers.AttachFakeUser(tasksController, u1.Id, u1.UserName, "User");

        var result = await tasksController.Details(t1.Id);
        Assert.IsType<ForbidResult>(result);

        //

        TestHelpers.AttachFakeUser(tasksController, u2.Id, u2.UserName, "Admin");
        result = await tasksController.Details(t1.Id);
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task MyTasksTest()
    {
        using var db = TestHelpers.InMemoryDb(nameof(MyTasksTest));
        var u1 = new AppUser { Id = "user1", UserName = "user1", FullName = "User One" };
        var u2 = new AppUser { Id = "user2", UserName = "user2", FullName = "User Two" };
        var p1 = new Project { Id = 1, Name = "P1", Description = "Project 1" };
        var t1 = new TaskItem
        {
            Id = 1,
            Title = "Task 1",
            Status = "Open",
            AssignedTo = u1,
            AssignedToId = u1.Id,
            Project = p1,
            SubmittedBy = u2,
            CreatedAt = DateTime.UtcNow.AddDays(-5)
        };
        var t2 = new TaskItem
        {
            Id = 2,
            Title = "Task 2",
            Status = "Implemented",
            AssignedTo = u1,
            AssignedToId = u1.Id,
            Project = p1,
            SubmittedBy = u1,
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        };
        var userManager = TestHelpers.MockUserManager(new List<AppUser> { u1, u2 });
        db.AddRange(u1, u2, p1, t1, t2);
        await db.SaveChangesAsync();

        var tasksController = new TasksController(
            db,
            TestHelpers.MockEnv(Path.GetTempPath()),
            userManager
        );
        TestHelpers.AttachFakeUser(tasksController, u1.Id, u1.UserName, "User");
        var result = await tasksController.MyTasks(null, null, null);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<TaskItem>>(viewResult.Model);
        Assert.Equal(1, model.Count);
        Assert.Single(model);
        Assert.Equal(1, model[0].Id);
    }

    [Fact]
    public async Task SubmitTest()
    {
        using var db = TestHelpers.InMemoryDb(nameof(SubmitTest));
        var u1 = new AppUser { Id = "user1", UserName = "user1", FullName = "User One" };
        var u2 = new AppUser { Id = "user2", UserName = "user2", FullName = "User Two" };
        var p1 = new Project { Id = 1, Name = "P1", Description = "Project 1" };
        var t1 = new TaskItem
        {
            Id = 1,
            Title = "Task 1",
            Status = "Open",
            AssignedTo = u1,
            AssignedToId = u1.Id,
            Project = p1,
            SubmittedBy = u2
        };
        db.AddRange(u1, u2, p1, t1);
        await db.SaveChangesAsync();

        var userManager = TestHelpers.MockUserManager(new List<AppUser> { u1, u2 });
        var tasksController = new TasksController(
            db,
            TestHelpers.MockEnv(Path.GetTempPath()),
            userManager
        );

        TestHelpers.AttachFakeUser(tasksController, u2.Id, u2.UserName, "User");
        var result = await tasksController.Submit(t1.Id);
        Assert.IsType<ForbidResult>(result);

        TestHelpers.AttachFakeUser(tasksController, u1.Id, u1.UserName, "User");
        result = await tasksController.Submit(t1.Id);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TaskSubmissionViewModel>(viewResult.Model);
        Assert.Equal(t1.Id, model.TaskId);
    }

    [Fact]
    public async Task SubmitPostTest()
    {
        using var db = TestHelpers.InMemoryDb(nameof(SubmitPostTest));
        var u1 = new AppUser { Id = "user1", UserName = "user1", FullName = "User One" };
        var u2 = new AppUser { Id = "user2", UserName = "user2", FullName = "User Two" };
        var p1 = new Project { Id = 1, Name = "P1", Description = "Project 1" };
        var t1 = new TaskItem
        {
            Id = 1,
            Title = "Task 1",
            Status = "Open",
            AssignedTo = u2,
            AssignedToId = u1.Id,
            Project = p1
        };
        db.AddRange(u1, p1, t1, u2);
        await db.SaveChangesAsync();

        var userManager = TestHelpers.MockUserManager(new List<AppUser> { u1, u2 });
        var tasksController = new TasksController(
            db,
            TestHelpers.MockEnv(Path.GetTempPath()),
            userManager
        );
        tasksController.TempData = TestHelpers.MockTempData();

        TestHelpers.AttachFakeUser(tasksController, u1.Id, u1.UserName, "User");

        var model = new TaskSubmissionViewModel
        {
            TaskId = 456,
            SubmissionDescription = "My submission",
            Files = new List<IFormFile>(),
            GithubLink = "https://myrepo.com/repo"
        };

        var result = await tasksController.Submit(model);
        Assert.IsType<NotFoundResult>(result);

        model.TaskId = t1.Id;
        result = await tasksController.Submit(model);
        Assert.IsType<ForbidResult>(result);

        TestHelpers.AttachFakeUser(tasksController, u2.Id, u2.UserName, "User");
        result = await tasksController.Submit(model);
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Dashboard", redirectResult.ActionName);

        model.Files.Add(TestHelpers.MockFormFile("file1.txt", System.Text.Encoding.UTF8.GetBytes("File 1 content")));
        result = await tasksController.Submit(model);
        redirectResult = Assert.IsType<RedirectToActionResult>(result);
        var saved = await db.Items
            .Include(t => t.SubmissionFiles)
            .FirstOrDefaultAsync(t => t.Id == t1.Id);
        Assert.Equal(1, saved.SubmissionFiles.Count);
        Assert.Equal("Submitted", saved.Status);
        Assert.Equal("https://myrepo.com/repo", saved.GithubLink);
        Assert.Equal("Task submitted successfully!", tasksController.TempData["SuccessMessage"]);
    }
}