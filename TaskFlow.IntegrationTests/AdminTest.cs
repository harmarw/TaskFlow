using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Web.Data;
using TaskFlow.Web.Models;
using Xunit;
using Microsoft.AspNetCore.Identity;

public class AdminIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AdminIntegrationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task AdminFunctionalityTest()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();

            if (!await db.Projects.AnyAsync(p => p.Id == 1))
            {
                db.Projects.Add(new Project { Id = 1, Name = "P1", Description = "Test Project" });
                await db.SaveChangesAsync();
            }
        }

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,  
            HandleCookies = true       
        });
        client.DefaultRequestHeaders.Add("X-User-Id", "admin1");
        client.DefaultRequestHeaders.Add("X-User-Name", "AdminUser");
        client.DefaultRequestHeaders.Add("X-User-Roles", "Admin");

        var get = await client.GetAsync("/Admin/CreateTask");
        get.EnsureSuccessStatusCode();
        var html = await get.Content.ReadAsStringAsync();
       
        var token = Regex.Match(
            html,
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase
        ).Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token));

        var form = new MultipartFormDataContent();
        form.Add(new StringContent("New Task from Admin"), "Title");
        form.Add(new StringContent("This is a task created by admin user."), "Description");
        form.Add(new StringContent("Open"), "Status");
        form.Add(new StringContent("1"), "ProjectId");
        form.Add(new StringContent(token), "__RequestVerificationToken");

        var fileBytes = System.Text.Encoding.UTF8.GetBytes("Sample file content");
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
        {
            Name = "Attachment",
            FileName = "sample.txt"
        };
        form.Add(fileContent, "Attachment", "sample.txt");

        var post = await client.PostAsync("/Admin/CreateTask", form);
        post.EnsureSuccessStatusCode(); 

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var created = await db.Items
                .OrderByDescending(t => t.Id)
                .FirstOrDefaultAsync(t => t.Title == "New Task from Admin");

            Assert.NotNull(created);
            Assert.Equal("Open", created!.Status);
            Assert.Equal(1, created.ProjectId);
        }

        var projectForms = new MultipartFormDataContent();
        projectForms.Add(new StringContent("New Project by Admin"), "Name");
        projectForms.Add(new StringContent("Project Description"), "Description");
        projectForms.Add(new StringContent(token), "__RequestVerificationToken");

        post = await client.PostAsync("/Admin/CreateProject", projectForms);
        post.EnsureSuccessStatusCode();
        var json = await post.Content.ReadAsStringAsync();
        Assert.Contains("\"success\":true", json);
        Assert.Contains("New Project by Admin", json);

        var deleteResult = await client.PostAsync("/Admin/DeleteTask/1", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "__RequestVerificationToken", token }
        }));
        deleteResult.EnsureSuccessStatusCode();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var deleted = await db.Items.FindAsync(1);
            Assert.Null(deleted);
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var newUser = new AppUser
            {
                Id = "userToManage",
                UserName = "userToManage",
                FullName = "User To Manage",
                Email = "new_appUser@taskflow.com",
            };
            await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>()
                .CreateAsync(newUser, "P@ssw0rd!");
            await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>()
                .AddToRoleAsync(newUser, "User");
            await db.SaveChangesAsync();
        }

        var changeRoleResult = await client.PostAsync("/Admin/ChangeRole", new FormUrlEncodedContent(
            new Dictionary<string, string> {
                { "userId", "userToManage" },
                { "newRole", "Moderator" },
                { "__RequestVerificationToken", token }
            }));
        changeRoleResult.EnsureSuccessStatusCode();

        using (var scope = _factory.Services.CreateScope())
        {
            var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = await userMgr.FindByIdAsync("userToManage");
            var roles = await userMgr.GetRolesAsync(user);
            Assert.Contains("Moderator", roles);
        }
    }
}
