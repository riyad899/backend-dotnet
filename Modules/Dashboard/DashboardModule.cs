using DotnetServer.Modules.Common.Interfaces;
using DotnetServer.Modules.Common.Models;
using DotnetServer.Modules.Auth.Models;

namespace DotnetServer.Modules.Dashboard
{
    public class DashboardModule : IModule
    {
        public IServiceCollection RegisterModule(IServiceCollection services)
        {
            return services;
        }

        public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            var dashboardGroup = endpoints.MapGroup("/api/dashboard")
                .WithTags("Dashboard");

            // Protected dashboard endpoint
            dashboardGroup.MapGet("/", GetDashboard)
                .WithName("GetDashboard")
                .WithOpenApi();

            dashboardGroup.MapGet("/stats", GetStats)
                .WithName("GetStats")
                .WithOpenApi();

            return endpoints;
        }

        private static IResult GetDashboard(HttpContext context)
        {
            // Check if user is authenticated
            if (context.Items["Authenticated"] as bool? != true)
            {
                return Results.Unauthorized();
            }

            var user = context.Items["User"] as UserInfo;

            return Results.Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Dashboard data retrieved",
                Data = new
                {
                    welcomeMessage = $"Welcome to your dashboard, {user?.Email}!",
                    user = user,
                    lastLogin = DateTime.UtcNow
                }
            });
        }

        private static IResult GetStats(HttpContext context)
        {
            // Check if user is authenticated
            if (context.Items["Authenticated"] as bool? != true)
            {
                return Results.Unauthorized();
            }

            var user = context.Items["User"] as UserInfo;

            return Results.Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Stats retrieved",
                Data = new
                {
                    userId = user?.Uid,
                    totalVisits = Random.Shared.Next(100, 1000),
                    activeProjects = Random.Shared.Next(1, 10),
                    pendingTasks = Random.Shared.Next(0, 20)
                }
            });
        }
    }
}
