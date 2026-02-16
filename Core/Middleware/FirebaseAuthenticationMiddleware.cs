using DotnetServer.Modules.Auth.Services;
using DotnetServer.Data.Repositories;

namespace DotnetServer.Core.Middleware
{
    public class FirebaseAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<FirebaseAuthenticationMiddleware> _logger;

        public FirebaseAuthenticationMiddleware(RequestDelegate next, ILogger<FirebaseAuthenticationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IFirebaseAuthService authService, IUserRepository userRepository)
        {
            var sessionCookie = context.Request.Cookies["session"];

            _logger.LogInformation($"Auth Middleware - Path: {context.Request.Path}, Has Session Cookie: {!string.IsNullOrEmpty(sessionCookie)}");

            if (!string.IsNullOrEmpty(sessionCookie))
            {
                try
                {
                    var userInfo = await authService.VerifySessionCookieAsync(sessionCookie);

                    // Get user from database to retrieve role
                    var user = await userRepository.GetByFirebaseUidAsync(userInfo.Uid);

                    _logger.LogInformation($"Auth Middleware - User authenticated: {user?.Email}, Role: {user?.Role}");

                    // Add user info to context items for use in endpoints
                    context.Items["User"] = userInfo;
                    context.Items["Authenticated"] = true;
                    context.Items["UserRole"] = user?.Role ?? "user";
                    context.Items["UserId"] = user?.Id;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Session verification failed: {ex.Message}");
                    context.Items["Authenticated"] = false;
                }
            }
            else
            {
                _logger.LogWarning("Auth Middleware - No session cookie found");
            }

            await _next(context);
        }
    }
}
