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

public class UserIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public UserIntegrationTests(CustomWebApplicationFactory factory) => _factory = factory;
    
    [Fact]
    public async Task UserFunctionalityTest()
    {
        string userId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db      = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await db.Database.EnsureCreatedAsync();

            if (!await roleMgr.RoleExistsAsync("User"))
                await roleMgr.CreateAsync(new IdentityRole("User"));

            var user = new AppUser { UserName = "user10@taskflow.com", Email = "user10@taskflow.com", FullName = "User Ten" };
            var create = await userMgr.CreateAsync(user, "P@ssw0rd!");
            Assert.True(create.Succeeded, string.Join("; ", create.Errors.Select(e => e.Description)));

            await userMgr.AddToRoleAsync(user, "User");
            userId = user.Id;

            var user2 = new AppUser { UserName = "user2@gmail.com", Email = "user2@gmail.com", FullName = "User Two" };
            var create2 = await userMgr.CreateAsync(user2, "P@ssw0rd!");
            Assert.True(create2.Succeeded, string.Join("; ", create2.Errors.Select(e => e.Description)));
            
            await userMgr.AddToRoleAsync(user2, "User");

            var project = new Project { Name = "P10", Description = "Project 10" };
            var project2 = new Project { Name = "P20", Description = "Project 20" };
            db.Projects.Add(project);
            db.Projects.Add(project2);
            await db.SaveChangesAsync();

            db.Items.AddRange(
                new TaskItem { Title = "User Task 1", Status = "Open",        ProjectId = project.Id, AssignedToId = userId, SubmittedById = userId, CreatedAt = DateTime.UtcNow },
                new TaskItem { Title = "User Task 2", Status = "In Progress", ProjectId = project.Id, AssignedToId = userId, SubmittedById = userId, CreatedAt = DateTime.UtcNow },
                new TaskItem { Title = "Other User Task", Status = "Open",    ProjectId = project2.Id, AssignedToId = user2.Id, SubmittedById = user2.Id, CreatedAt = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,
            HandleCookies = true
        });

        client.DefaultRequestHeaders.Add("X-User-Id", userId);
        client.DefaultRequestHeaders.Add("X-User-Name", "User Ten");
        client.DefaultRequestHeaders.Add("X-User-Roles", "User");

        var dashboardResponse = await client.GetAsync("/Home/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();

        var html = await dashboardResponse.Content.ReadAsStringAsync();
        Assert.Contains("User Task 1", html);
        Assert.Contains("User Task 2", html);
        Assert.DoesNotContain("Other User Task", html);

        int task1Id;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var task1 = await db.Items.FirstAsync(t => t.Title == "User Task 1");
            task1Id = task1.Id;
        }

        string? token = null;
        var get = await client.GetAsync($"/Tasks/Details/{task1Id}"); // or page that renders the submit form
        if (get.IsSuccessStatusCode)
        {
            var html2 = await get.Content.ReadAsStringAsync();
            var m = Regex.Match(html2, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""", RegexOptions.IgnoreCase);
            if (m.Success) token = m.Groups[1].Value;
        }

        var form = new MultipartFormDataContent
        {
            { new StringContent(task1Id.ToString()), "TaskId" },
            { new StringContent("Submitting my work."), "SubmissionDescription" }
        };
        if (!string.IsNullOrEmpty(token))
            form.Add(new StringContent(token), "__RequestVerificationToken");

        var fileBytes = System.Text.Encoding.UTF8.GetBytes("submission file content");
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(fileContent, "Attachment", "submission.txt");

        var post = await client.PostAsync("/Tasks/Submit", form);  
        post.EnsureSuccessStatusCode();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var updated = await db.Items.SingleAsync(t => t.Id == task1Id); 

            Assert.Equal("Submitted", updated.Status);
            Assert.Equal(userId, updated.SubmittedById);

        }

    }

}
