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

public class ModeratorControllerTest
{
    [Fact]
    public async Task ReviewSubmissionsTest()
    {
        using var db = TestHelpers.InMemoryDb(nameof(ReviewSubmissionsTest));

        var u1 = new AppUser { Id = "user1", UserName = "user1", FullName = "User One" };
        var u2 = new AppUser { Id = "user2", UserName = "user2", FullName = "User Two" };
        var u3 = new AppUser { Id = "user3", UserName = "user3", FullName = "User Three" };
        var u4 = new AppUser { Id = "user4", UserName = "user4", FullName = "User Four" };

        var p1 = new Project { Id = 1, Name = "P1", Description = "Project 1" };
        var p2 = new Project { Id = 2, Name = "P2", Description = "Project 2" };
        var p3 = new Project { Id = 3, Name = "P3", Description = "Project 3" };

        db.AddRange(u1, u2, u3, u4, p1, p2, p3);
        await db.SaveChangesAsync();

        db.Items.AddRange(
            new TaskItem { Id = 1, Title = "Task 1", Status = "Submitted",
                AssignedToId = u1.Id, SubmittedById = u2.Id, ProjectId = p1.Id },

            new TaskItem { Id = 2, Title = "Task 2", Status = "In Progress",
                AssignedToId = u2.Id, SubmittedById = u3.Id, ProjectId = p1.Id },

            new TaskItem { Id = 3, Title = "Task 3", Status = "Submitted",
                AssignedToId = u3.Id, SubmittedById = u4.Id, ProjectId = p2.Id },

            new TaskItem { Id = 4, Title = "Task 4", Status = "Completed",
                AssignedToId = u1.Id, SubmittedById = u4.Id, ProjectId = p2.Id },

            new TaskItem { Id = 5, Title = "Task 5", Status = "Pending",
                AssignedToId = u2.Id, SubmittedById = u1.Id, ProjectId = p3.Id }
        );
        await db.SaveChangesAsync();

        Assert.Equal(5, await db.Items.CountAsync());

        var controller = new ModeratorController(db);

        var result = await controller.ReviewSubmissions();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<System.Collections.Generic.List<TaskItem>>(viewResult.Model);
        Assert.All(model, t => Assert.Equal("Submitted", t.Status));
        Assert.Equal(2, model.Count);                 
        Assert.Contains(model, t => t.Id == 1);
        Assert.Contains(model, t => t.Id == 3);
    }

    [Fact]
    public async Task SubmissionDetailsTest()
    {
        using var db = TestHelpers.InMemoryDb(nameof(SubmissionDetailsTest));

        var u1 = new AppUser { Id = "user1", UserName = "user1", FullName = "User One" };
        var p1 = new Project { Id = 1, Name = "P1", Description = "Project 1" };

        db.AddRange(u1, p1);
        await db.SaveChangesAsync();

        var taskItem = new TaskItem
        {
            Id = 1,
            Title = "Task 1",
            Status = "Submitted",
            SubmittedById = u1.Id,
            ProjectId = p1.Id, 
            SubmissionFiles = new List<SubmissionFile>
            {
                new SubmissionFile { Id = 1, FileName = "file1.txt" },
                new SubmissionFile { Id = 2, FileName = "file2.txt" }
            }
        };
        db.Items.Add(taskItem);
        await db.SaveChangesAsync();

        var controller = new ModeratorController(db);

        var result = await controller.SubmissionDetails(taskItem.Id);

        var partialViewResult = Assert.IsType<PartialViewResult>(result);
        Assert.Equal("SubmissionDetailsPartial", partialViewResult.ViewName);
        var model = Assert.IsType<TaskItem>(partialViewResult.Model);
        Assert.Equal(taskItem.Id, model.Id);
        Assert.Equal(u1.Id, model.SubmittedById);
        Assert.Equal(p1.Id, model.ProjectId);
    }

    [Fact]
    public async Task ReviewTest()
    {
        using var db = TestHelpers.InMemoryDb(nameof(ReviewTest));

        var u1 = new AppUser { Id = "mod1", UserName = "mod1", FullName = "Moderator One" };
        db.Add(u1);
        await db.SaveChangesAsync();

        var controller = new ModeratorController(db);
        TestHelpers.AttachFakeUser(controller, u1.Id, u1.UserName, "Moderator");

        var result = await controller.Review(1, "Accept", null);
        var jsonResult = Assert.IsType<JsonResult>(result);
        Assert.False((bool)jsonResult.Value.GetType().GetProperty("success").GetValue(jsonResult.Value));

        var taskItem = new TaskItem
        {
            Id = 1,
            Title = "Task 1",
            Status = "Submitted",
        };
        db.Items.Add(taskItem);
        await db.SaveChangesAsync();    

        result = await controller.Review(taskItem.Id, "Accept", "No problems found");
        jsonResult = Assert.IsType<JsonResult>(result);
        Assert.True((bool)jsonResult.Value.GetType().GetProperty("success").GetValue(jsonResult.Value));

        var updatedTask = await db.Items.FindAsync(taskItem.Id);
        Assert.Equal("Implemented", updatedTask.Status);
    }
}