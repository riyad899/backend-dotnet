using System.Text.Json;
using DotnetServer.Modules.Auth.Models;

namespace DotnetServer.Modules.Auth.Services
{
    public interface IFirebaseAuthService
    {
        Task<AuthResponse> RegisterAsync(string email, string password, string displayName);
        Task<AuthResponse> LoginAsync(string email, string password);
        Task<UserInfo> VerifyIdTokenAsync(string idToken);
        Task<string> CreateSessionCookieAsync(string idToken, TimeSpan expiresIn);
        Task<UserInfo> VerifySessionCookieAsync(string sessionCookie);
    }

    public class FirebaseAuthService : IFirebaseAuthService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;
        private readonly ILogger<FirebaseAuthService> _logger;

        public FirebaseAuthService(IConfiguration configuration, ILogger<FirebaseAuthService> logger)
        {
            _apiKey = configuration["Firebase:ApiKey"] ?? "AIzaSyCiK074S-oEZhbVOcjEkV9KxnSg8Tzwr9U";
            _httpClient = new HttpClient();
            _logger = logger;
        }

        public async Task<AuthResponse> RegisterAsync(string email, string password, string displayName)
        {
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={_apiKey}";

            var payload = new
            {
                email,
                password,
                displayName,
                returnSecureToken = true
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"Firebase registration failed: {responseBody}");
                throw new Exception($"Registration failed: {responseBody}");
            }

            var authResponse = JsonSerializer.Deserialize<AuthResponse>(responseBody, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return authResponse ?? throw new Exception("Failed to parse authentication response");
        }

        public async Task<AuthResponse> LoginAsync(string email, string password)
        {
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={_apiKey}";

            var payload = new
            {
                email,
                password,
                returnSecureToken = true
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"Firebase login failed: {responseBody}");
                throw new Exception($"Login failed: {responseBody}");
            }

            var authResponse = JsonSerializer.Deserialize<AuthResponse>(responseBody, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return authResponse ?? throw new Exception("Failed to parse authentication response");
        }

        public async Task<UserInfo> VerifyIdTokenAsync(string idToken)
        {
            try
            {
                if (FirebaseAdmin.FirebaseApp.DefaultInstance != null)
                {
                    var decodedToken = await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);

                    return new UserInfo
                    {
                        Uid = decodedToken.Uid,
                        Email = decodedToken.Claims.ContainsKey("email") ? decodedToken.Claims["email"].ToString() ?? "" : "",
                        DisplayName = decodedToken.Claims.ContainsKey("name") ? decodedToken.Claims["name"].ToString() : null,
                        EmailVerified = decodedToken.Claims.ContainsKey("email_verified") && (bool)decodedToken.Claims["email_verified"]
                    };
                }
                else
                {
                    // Fallback: verify using Firebase REST API
                    return await VerifyIdTokenViaRestApiAsync(idToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Token verification failed: {ex.Message}");
                throw;
            }
        }

        public async Task<UserInfo> VerifySessionCookieAsync(string sessionCookie)
        {
            try
            {
                if (FirebaseAdmin.FirebaseApp.DefaultInstance != null)
                {
                    var decodedToken = await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.VerifySessionCookieAsync(sessionCookie);

                    return new UserInfo
                    {
                        Uid = decodedToken.Uid,
                        Email = decodedToken.Claims.ContainsKey("email") ? decodedToken.Claims["email"].ToString() ?? "" : "",
                        DisplayName = decodedToken.Claims.ContainsKey("name") ? decodedToken.Claims["name"].ToString() : null,
                        EmailVerified = decodedToken.Claims.ContainsKey("email_verified") && (bool)decodedToken.Claims["email_verified"]
                    };
                }
                else
                {
                    // Fallback: treat session cookie as ID token
                    return await VerifyIdTokenViaRestApiAsync(sessionCookie);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Session cookie verification failed: {ex.Message}");
                throw;
            }
        }

        public async Task<string> CreateSessionCookieAsync(string idToken, TimeSpan expiresIn)
        {
            try
            {
                if (FirebaseAdmin.FirebaseApp.DefaultInstance != null)
                {
                    var sessionCookie = await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.CreateSessionCookieAsync(
                        idToken,
                        new FirebaseAdmin.Auth.SessionCookieOptions { ExpiresIn = expiresIn }
                    );
                    return sessionCookie;
                }
                else
                {
                    // Fallback: return the ID token itself as session cookie
                    _logger.LogWarning("Firebase Admin SDK not initialized. Using ID token as session cookie.");
                    return idToken;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Session cookie creation failed: {ex.Message}");
                throw;
            }
        }

        private async Task<UserInfo> VerifyIdTokenViaRestApiAsync(string idToken)
        {
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:lookup?key={_apiKey}";

            var payload = new { idToken };
            var content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("Token verification failed");
            }

            var result = JsonSerializer.Deserialize<JsonElement>(responseBody);
            var users = result.GetProperty("users");

            if (users.GetArrayLength() == 0)
            {
                throw new Exception("User not found");
            }

            var user = users[0];
            return new UserInfo
            {
                Uid = user.GetProperty("localId").GetString() ?? "",
                Email = user.TryGetProperty("email", out var email) ? email.GetString() ?? "" : "",
                DisplayName = user.TryGetProperty("displayName", out var displayName) ? displayName.GetString() : null,
                EmailVerified = user.TryGetProperty("emailVerified", out var verified) && verified.GetBoolean()
            };
        }
    }
}
