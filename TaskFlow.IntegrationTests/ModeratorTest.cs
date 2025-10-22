using System.Net;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Web.Data;
using Xunit;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Web.Models;
using Microsoft.AspNetCore.Identity;

public class ModeratorIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ModeratorIntegrationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task ReviewSubmissions_RequiresModerator()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            await db.Database.EnsureCreatedAsync();

            var p1 = new Project { Id = 1, Name = "P1", Description = "Project 1" };
            db.Projects.Add(p1);

            var p2 = new Project { Id = 2, Name = "P2", Description = "Project 2" };
            db.Projects.Add(p2);

            var u1 = new AppUser { Id = "user1", UserName = "u1@test.local", Email = "u1@test.local", FullName = "User One" };
            var moderator = new AppUser { Id = "moderator1", UserName = "ModERATOR", Email = "moderator@gmail.com", FullName = "Moderator One" };
            await userMgr.CreateAsync(u1, "P@ssw0rd!");
            await userMgr.CreateAsync(moderator, "P@ssw0rd!");
            await userMgr.AddToRoleAsync(moderator, "Moderator");

            await db.SaveChangesAsync();

            db.Items.Add(new TaskItem {
                Id = 1,
                Title = "Task 1",
                Status = "Submitted",
                ProjectId = p1.Id,
                AssignedToId = u1.Id,
                SubmittedById = u1.Id,
                CreatedAt = DateTime.UtcNow
            });

            db.Items.Add(new TaskItem {
                Id = 2,
                Title = "Task 2",
                Status = "Submitted",
                ProjectId = p2.Id,
                AssignedToId = u1.Id,
                SubmittedById = u1.Id,
                CreatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync(); 
        }

        var anon = _factory.CreateClient();
        var resAnon = await anon.GetAsync("/Moderator/ReviewSubmissions");
        Assert.Equal(HttpStatusCode.Unauthorized, resAnon.StatusCode);

        var user = _factory.CreateClient();
        user.DefaultRequestHeaders.Add("X-User-Id", "u1");
        user.DefaultRequestHeaders.Add("X-User-Name", "Alice");
        user.DefaultRequestHeaders.Add("X-User-Roles", "User");
        user.DefaultRequestHeaders.Add("X-User-Email", "alice@hmail.com");
        var resUser = await user.GetAsync("/Moderator/ReviewSubmissions");
        Assert.Equal(HttpStatusCode.Forbidden, resUser.StatusCode);

        var mod = _factory.CreateClient();
        mod.DefaultRequestHeaders.Add("X-User-Id", "moderator1");
        mod.DefaultRequestHeaders.Add("X-User-Name", "ModERATOR");
        mod.DefaultRequestHeaders.Add("X-User-Roles", "Moderator");
        var resMod = await mod.GetAsync("/Moderator/ReviewSubmissions");
        Assert.Equal(HttpStatusCode.OK, resMod.StatusCode);

        var tasks = await resMod.Content.ReadAsStringAsync();
        Assert.Contains("Task 1", tasks);

        var submissionDetails = await mod.GetAsync("/Moderator/SubmissionDetails/1");
        Assert.Equal(HttpStatusCode.OK, submissionDetails.StatusCode);

        var res = await mod.PostAsync($"/Moderator/Review?id=1&actionType=Accept&comment=done", content: null);
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadAsStringAsync();
        Assert.Contains("\"success\":true", json);

        res = await mod.PostAsync($"/Moderator/Review?id=2&actionType=Reject&comment=needs work", content: null);
        res.EnsureSuccessStatusCode();
        json = await res.Content.ReadAsStringAsync();
        Assert.Contains("\"success\":true", json);
        var task2Val = await mod.GetAsync($"/Tasks/Details/2");
        var task2Content = await task2Val.Content.ReadAsStringAsync();
        Assert.Contains("Rejected", task2Content);
    }
}
