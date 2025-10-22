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

public class HomeControllerTest{

    [Fact]
    public async Task IndexTest(){
        using var db = TestHelpers.InMemoryDb(nameof(IndexTest));
        var homeController = new HomeController(
            TestHelpers.MockLogger<HomeController>(),
            db
        );
        var u1 = new AppUser { Id = "user1", UserName = "user1", FullName = "User One" };
        await db.AddAsync(u1);
        await db.SaveChangesAsync();
        
        TestHelpers.AttachFakeUser(homeController, u1.Id, u1.UserName, "User"); 

        var result = homeController.Index();
        var viewResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Dashboard", viewResult.ActionName);
        Assert.Equal("Home", viewResult.ControllerName);
    }

    [Fact]
    public async Task DashboardTest()
    {
        using var db = TestHelpers.InMemoryDb(nameof(DashboardTest));

        var u1 = new AppUser { Id = "user1", UserName = "user1", FullName = "User One" };
        var p1 = new Project { Id = 1, Name = "P1", Description = "Project 1" };

        var moderator = new AppUser { Id = "mod1", UserName = "mod1", FullName = "Moderator One" };

        db.AddRange(u1, p1, moderator);
        await db.SaveChangesAsync();

        db.Items.AddRange(
            new TaskItem { Id = 1, Title = "Task 1", Status = "Submitted",
                AssignedToId = u1.Id, SubmittedById = u1.Id, ProjectId = p1.Id,
                Project = p1, ReviewedBy =  moderator, CreatedAt = DateTime.UtcNow.AddDays(-1) },

            new TaskItem { Id = 2, Title = "Task 2", Status = "In Progress",
                AssignedToId = u1.Id, SubmittedById = u1.Id, ProjectId = p1.Id,
                Project = p1, ReviewedBy =  moderator, CreatedAt = DateTime.UtcNow.AddDays(-2) }
        );
        await db.SaveChangesAsync();

        var homeController = new HomeController(
            TestHelpers.MockLogger<HomeController>(),
            db
        );

        TestHelpers.AttachFakeUser(homeController, u1.Id, u1.UserName, "User");

        var result = await homeController.Dashboard();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<TaskItem>>(viewResult.Model);
        Assert.Equal(2, model.Count);
    }
}