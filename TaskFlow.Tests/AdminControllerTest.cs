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
using System.Security.Claims;                 
using Microsoft.AspNetCore.Http;             
using Microsoft.AspNetCore.Mvc;     
using Microsoft.AspNetCore.Mvc.ViewFeatures;     
using Microsoft.Extensions.Logging;    


static class TestHelpers
{
    public static AppDbContext InMemoryDb(string name)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new AppDbContext(options);
    }

    public static UserManager<AppUser> MockUserManager(List<AppUser>? backing = null)
    {
        var store = new Mock<IUserStore<AppUser>>();
        var mgr = new Mock<UserManager<AppUser>>(store.Object, null, null, null, null, null, null, null, null);

        backing ??= new List<AppUser>();
        var queryable = backing.AsQueryable();
        mgr.Setup(m => m.Users).Returns(queryable);

        mgr.Setup(m => m.FindByIdAsync(It.IsAny<string>()))
           .ReturnsAsync((string id) => backing.FirstOrDefault(u => u.Id == id));

        mgr.Setup(m => m.GetRolesAsync(It.IsAny<AppUser>()))
           .ReturnsAsync((AppUser u) => u is null ? new List<string>() : new List<string> { "User" });

        mgr.Setup(m => m.RemoveFromRolesAsync(It.IsAny<AppUser>(), It.IsAny<IEnumerable<string>>()))
           .ReturnsAsync(IdentityResult.Success);

        mgr.Setup(m => m.AddToRoleAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
           .ReturnsAsync(IdentityResult.Success);

        mgr.Setup(m => m.UpdateAsync(It.IsAny<AppUser>()))
           .ReturnsAsync(IdentityResult.Success);

        mgr.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync((ClaimsPrincipal p) =>
            {
                var id = p.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return backing!.FirstOrDefault(u => u.Id == id);
            });
        mgr.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>()))
            .Returns((ClaimsPrincipal p) =>
                p.FindFirst(ClaimTypes.NameIdentifier)?.Value);

        return mgr.Object;
    }

    public static RoleManager<IdentityRole> MockRoleManager()
    {
        var store = new Mock<IRoleStore<IdentityRole>>();
        return new RoleManager<IdentityRole>(store.Object, null, null, null, null);
    }

    public static IWebHostEnvironment MockEnv(string webRoot)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.WebRootPath).Returns(webRoot);
        return env.Object;
    }

    public static IFormFile MockFormFile(string fileName, byte[] content)
    {
        var stream = new MemoryStream(content);
        var file = new Mock<IFormFile>();
        file.Setup(f => f.FileName).Returns(fileName);
        file.Setup(f => f.Length).Returns(content.Length);
        file.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns<Stream, CancellationToken>((s, _) => stream.CopyToAsync(s));
        return file.Object;
    }

    public static void AttachFakeUser(Controller controller, string userId, string userName, string role)
    {
        var claims = new List<System.Security.Claims.Claim>
        {
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, userId),
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, userName),
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, role)
        };

        var identity = new System.Security.Claims.ClaimsIdentity(claims, "TestAuthType");
        var principal = new System.Security.Claims.ClaimsPrincipal(identity);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    public static ITempDataDictionary MockTempData()
    {
        var httpContext = new DefaultHttpContext();
        var tempDataProvider = new Mock<ITempDataProvider>();
        var tempData = new TempDataDictionary(httpContext, tempDataProvider.Object);
        return tempData;
    }

    public static ILogger<T> MockLogger<T>()
    {
        var loggerMock = new Mock<ILogger<T>>();
        return loggerMock.Object;
    }
}

public class AdminControllerTests
{
    [Fact]
    public void ReturnsView()
    {
        using var db = TestHelpers.InMemoryDb("ReturnsViewDb");
        var adminController = new AdminController(
            db,
            TestHelpers.MockEnv(Path.GetTempPath()),
            TestHelpers.MockUserManager(),
            TestHelpers.MockRoleManager()
        );
        var result = adminController.CreateTask();
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task CreateTaskTest(){
        using var db = TestHelpers.InMemoryDb("CreateTaskDb");
        var webRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(webRoot);
        try{
            var adminController = new AdminController(
                db,
                TestHelpers.MockEnv(webRoot),
                TestHelpers.MockUserManager(),
                TestHelpers.MockRoleManager()
            );

            var taskItem = new TaskItem
            {
                Id = 0,
                Title = "Test Task",
                Description = "This is a test task",
                ProjectId = 0,
            };
            var file = TestHelpers.MockFormFile("test.txt", System.Text.Encoding.UTF8.GetBytes("Hello, World!"));
            var result = adminController.CreateTask(taskItem, file).Result;
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
            Assert.Equal("Tasks", redirect.ControllerName);

            var saved = await db.Items.SingleAsync();
            Assert.NotNull(saved.AttachmentPath);
            Assert.StartsWith("/uploads/", saved.AttachmentPath);
            var physical = Path.Combine(webRoot, saved.AttachmentPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(physical));
        }
        finally
        {
            if (Directory.Exists(webRoot))
            {
                Directory.Delete(webRoot, true);
            }
        }
    }
    [Fact]
    public async Task CreateProjectTest(){
        using var db = TestHelpers.InMemoryDb("CreateProjectDb");
        var adminController = new AdminController(
            db,
            TestHelpers.MockEnv(Path.GetTempPath()),
            TestHelpers.MockUserManager(),
            TestHelpers.MockRoleManager()
        );

        var project = new Project
        {
            Id = 0,
            Name = "Test Project",
            Description = "This is a test project"
        };

        var result = await adminController.CreateProject(project);
        var jsonResult = Assert.IsType<JsonResult>(result);
        
        Assert.True((bool)jsonResult.Value!.GetType().GetProperty("success")!.GetValue(jsonResult.Value)!);
        Assert.Equal("Test Project", jsonResult.Value!.GetType().GetProperty("name")!.GetValue(jsonResult.Value)!);

        var saved = await db.Projects.SingleAsync();
        Assert.Equal("Test Project", saved.Name);
    }
    [Fact]
    public async Task DeleteTaskTest(){
        using var db = TestHelpers.InMemoryDb("DeleteTaskDb");
        var adminController = new AdminController(
            db,
            TestHelpers.MockEnv(Path.GetTempPath()),
            TestHelpers.MockUserManager(),
            TestHelpers.MockRoleManager()
        );

        var taskItem1 = new TaskItem
        {
            Id = 1,
            Title = "Task to Delete",
            Description = "This task will be deleted",
            ProjectId = 0,
        };
        var taskItem2 = new TaskItem
        {
            Id = 2,
            Title = "Task to Keep",
            Description = "This task will remain",
            ProjectId = 0,
        };
        db.Items.Add(taskItem1);
        db.Items.Add(taskItem2);
        await db.SaveChangesAsync();

        var result = await adminController.DeleteTask(taskItem1.Id);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Tasks", redirect.ControllerName);

        var tasksCount = await db.Items.CountAsync();
        Assert.Equal(1, tasksCount);

        var saved = db.Items.Single();
        Assert.Equal("Task to Keep", saved.Title);
    }

    [Fact]
    public async Task ManageUsersTest(){
        var newUsers = new List<AppUser>
        {
            new AppUser { Id = "1", FullName = "user1" },
            new AppUser { Id = "2", FullName = "user2" }
        };
        var mockUserManager = TestHelpers.MockUserManager(newUsers);
        using var db = TestHelpers.InMemoryDb("ManageUsersDb");
        var adminController = new AdminController(
            db,
            TestHelpers.MockEnv(Path.GetTempPath()),
            mockUserManager,
            TestHelpers.MockRoleManager()
        );
        var result = await adminController.ManageUsers();
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal(2, viewResult.Model is List<(AppUser User, IList<string> Roles)> model ? model.Count : 0);
    }
}