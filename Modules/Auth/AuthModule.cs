using DotnetServer.Modules.Common.Interfaces;
using DotnetServer.Modules.Common.Models;
using DotnetServer.Modules.Auth.Models;
using DotnetServer.Modules.Auth.Services;
using DotnetServer.Data.Repositories;
using DotnetServer.Data.Entities;
using Microsoft.AspNetCore.Authentication;

namespace DotnetServer.Modules.Auth
{
    public class AuthModule : IModule
    {
        public IServiceCollection RegisterModule(IServiceCollection services)
        {
            services.AddScoped<IFirebaseAuthService, FirebaseAuthService>();
            services.AddScoped<IUserRepository, UserRepository>();
            return services;
        }

        public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            var authGroup = endpoints.MapGroup("/api/auth")
                .WithTags("Authentication");

            authGroup.MapPost("/register", Register)
                .WithName("Register")
                .WithOpenApi();

            authGroup.MapPost("/login", Login)
                .WithName("Login")
                .WithOpenApi();

            authGroup.MapPost("/logout", Logout)
                .WithName("Logout")
                .WithOpenApi();

            authGroup.MapGet("/me", GetCurrentUser)
                .RequireAuthorization()
                .WithName("GetCurrentUser")
                .WithOpenApi();

            authGroup.MapGet("/verify", VerifyToken)
                .WithName("VerifyToken")
                .WithOpenApi();

            return endpoints;
        }

        private static async Task<IResult> Register(
            RegisterRequest request,
            IFirebaseAuthService authService,
            IUserRepository userRepository,
            HttpContext context)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
                {
                    return Results.BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Email and password are required"
                    });
                }

                // Check if user already exists in database
                if (await userRepository.ExistsAsync(request.Email))
                {
                    return Results.BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "User already exists"
                    });
                }

                // Register with Firebase
                var authResponse = await authService.RegisterAsync(request.Email, request.Password, request.DisplayName);

                // Save user to database
                var user = new User
                {
                    FirebaseUid = authResponse.LocalId,
                    Email = authResponse.Email ?? request.Email,
                    DisplayName = request.DisplayName,
                    EmailVerified = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    LastLogin = DateTime.UtcNow
                };

                await userRepository.CreateAsync(user);

                // Create session cookie for better security
                var sessionCookie = await authService.CreateSessionCookieAsync(
                    authResponse.IdToken,
                    TimeSpan.FromDays(5)
                );

                // Set secure cookie
                context.Response.Cookies.Append("session", sessionCookie, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = false,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(5)
                });

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Registration successful",
                    Data = new
                    {
                        email = authResponse.Email,
                        userId = authResponse.LocalId,
                        idToken = authResponse.IdToken,
                        expiresIn = authResponse.ExpiresIn,
                        dbUserId = user.Id
                    }
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> Login(
            LoginRequest request,
            IFirebaseAuthService authService,
            IUserRepository userRepository,
            HttpContext context)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
                {
                    return Results.BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Email and password are required"
                    });
                }

                // Login with Firebase
                var authResponse = await authService.LoginAsync(request.Email, request.Password);

                // Update last login in database
                var user = await userRepository.GetByFirebaseUidAsync(authResponse.LocalId);
                if (user != null)
                {
                    user.LastLogin = DateTime.UtcNow;
                    await userRepository.UpdateAsync(user);
                }

                // Create session cookie for better security
                var sessionCookie = await authService.CreateSessionCookieAsync(
                    authResponse.IdToken,
                    TimeSpan.FromDays(5)
                );

                // Set secure cookie
                context.Response.Cookies.Append("session", sessionCookie, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = false,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(5)
                });

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Login successful",
                    Data = new
                    {
                        email = authResponse.Email,
                        userId = authResponse.LocalId,
                        uid = authResponse.LocalId,
                        token = authResponse.IdToken,
                        idToken = authResponse.IdToken,
                        expiresIn = authResponse.ExpiresIn,
                        role = user?.Role ?? "user",
                        displayName = user?.DisplayName
                    }
                });
            }
            catch (Exception ex)
            {
                return Results.Unauthorized();
            }
        }

        private static IResult Logout(HttpContext context)
        {
            context.Response.Cookies.Delete("session");

            return Results.Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Logout successful"
            });
        }

        private static async Task<IResult> GetCurrentUser(
            HttpContext context,
            IFirebaseAuthService authService)
        {
            try
            {
                var sessionCookie = context.Request.Cookies["session"];

                if (string.IsNullOrEmpty(sessionCookie))
                {
                    return Results.Unauthorized();
                }

                var userInfo = await authService.VerifySessionCookieAsync(sessionCookie);

                return Results.Ok(new ApiResponse<UserInfo>
                {
                    Success = true,
                    Message = "User retrieved successfully",
                    Data = userInfo
                });
            }
            catch
            {
                return Results.Unauthorized();
            }
        }

        private static async Task<IResult> VerifyToken(
            HttpContext context,
            IFirebaseAuthService authService)
        {
            try
            {
                var sessionCookie = context.Request.Cookies["session"];

                if (string.IsNullOrEmpty(sessionCookie))
                {
                    return Results.Ok(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "No session found",
                        Data = new { authenticated = false }
                    });
                }

                var userInfo = await authService.VerifySessionCookieAsync(sessionCookie);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Session is valid",
                    Data = new
                    {
                        authenticated = true,
                        user = userInfo
                    }
                });
            }
            catch
            {
                return Results.Ok(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Invalid session",
                    Data = new { authenticated = false }
                });
            }
        }
    }
}
