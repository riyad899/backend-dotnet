using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using DotnetServer.Core.Extensions;
using DotnetServer.Core.Middleware;
using DotnetServer.Core.Services;
using DotnetServer.Data;
using Microsoft.EntityFrameworkCore;
using System.IO;
using DotNetEnv;

Env.Load();

var builder = WebApplication.CreateBuilder(args);
builder.Configuration["Firebase:ApiKey"] = Environment.GetEnvironmentVariable("FIREBASE_API_KEY");
builder.Configuration["Firebase:AuthDomain"] = Environment.GetEnvironmentVariable("FIREBASE_AUTH_DOMAIN");
builder.Configuration["Firebase:ProjectId"] = Environment.GetEnvironmentVariable("FIREBASE_PROJECT_ID");
builder.Configuration["Firebase:StorageBucket"] = Environment.GetEnvironmentVariable("FIREBASE_STORAGE_BUCKET");
builder.Configuration["Firebase:MessagingSenderId"] = Environment.GetEnvironmentVariable("FIREBASE_MESSAGING_SENDER_ID");
builder.Configuration["Firebase:AppId"] = Environment.GetEnvironmentVariable("FIREBASE_APP_ID");

var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

var serviceAccountPath = Path.Combine(builder.Environment.ContentRootPath, "firebase-service-account.json");
if (File.Exists(serviceAccountPath))
{
    FirebaseApp.Create(new AppOptions()
    {
        Credential = GoogleCredential.FromFile(serviceAccountPath)
    });
}
else
{
    try
    {
        FirebaseApp.Create(new AppOptions()
        {
            ProjectId = Environment.GetEnvironmentVariable("FIREBASE_PROJECT_ID") ?? "test-30c7d"
        });
    }
    catch
    {
    }
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.AddScoped<IImageUploadService, ImageUploadService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy =>
        {
            policy.WithOrigins("http://localhost:5173", "http://localhost:5174", "http://localhost:3000")
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        });
});

builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromDays(5);
        options.LoginPath = "/api/auth/login";
        options.AccessDeniedPath = "/api/auth/login";
    });

builder.Services.AddAuthorization();

builder.Services.RegisterModules();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseDeveloperExceptionPage();
}

app.UseMiddleware<ErrorHandlingMiddleware>();

app.UseCors("AllowAll");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();

    var sql = @"
        DO $$
        BEGIN
            IF NOT EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_name = 'users' AND column_name = 'role'
            ) THEN
                ALTER TABLE users ADD COLUMN role character varying(50) NOT NULL DEFAULT 'user';
            END IF;
        END $$;

        UPDATE users SET role = 'user' WHERE role IS NULL OR role = '';
    ";
    db.Database.ExecuteSqlRaw(sql);

    try
    {
        var employeeExists = db.Employees.Any();

        if (!employeeExists)
        {
            var seedSql = @"
                INSERT INTO employees (name, nid, email, phone, department, position, date_of_birth, joining_date, salary, address, created_at, updated_at, created_by)
                VALUES
                    ('John Smith', '1234567890', 'john.smith@company.com', '+8801712345678', 'IT', 'Senior Developer', '1990-05-15', '2020-01-10', 75000, 'Dhaka, Gulshan-2', NOW(), NOW(), 1),
                    ('Sarah Johnson', '2345678901', 'sarah.johnson@company.com', '+8801723456789', 'HR', 'HR Manager', '1988-08-22', '2019-03-15', 65000, 'Dhaka, Banani', NOW(), NOW(), 1),
                    ('Michael Chen', '3456789012', 'michael.chen@company.com', '+8801734567890', 'IT', 'DevOps Engineer', '1992-11-30', '2021-06-20', 70000, 'Dhaka, Dhanmondi', NOW(), NOW(), 1),
                    ('Emily Davis', '4567890123', 'emily.davis@company.com', '+8801745678901', 'Finance', 'Senior Accountant', '1985-03-18', '2018-09-01', 68000, 'Dhaka, Uttara', NOW(), NOW(), 1),
                    ('David Wilson', '5678901234', 'david.wilson@company.com', '+8801756789012', 'Marketing', 'Marketing Manager', '1987-07-25', '2019-11-12', 72000, 'Dhaka, Mirpur', NOW(), NOW(), 1),
                    ('Lisa Anderson', '6789012345', 'lisa.anderson@company.com', '+8801767890123', 'IT', 'Frontend Developer', '1994-02-14', '2022-02-01', 60000, 'Dhaka, Mohakhali', NOW(), NOW(), 1),
                    ('James Brown', '7890123456', 'james.brown@company.com', '+8801778901234', 'Operations', 'Operations Manager', '1986-09-10', '2017-05-20', 80000, 'Dhaka, Bashundhara', NOW(), NOW(), 1),
                    ('Maria Garcia', '8901234567', 'maria.garcia@company.com', '+8801789012345', 'HR', 'Recruitment Specialist', '1991-12-05', '2020-08-15', 55000, 'Dhaka, Baridhara', NOW(), NOW(), 1),
                    ('Robert Martinez', '9012345678', 'robert.martinez@company.com', '+8801790123456', 'Finance', 'Financial Analyst', '1989-04-28', '2021-01-10', 62000, 'Dhaka, Lalmatia', NOW(), NOW(), 1),
                    ('Jennifer Lee', '0123456789', 'jennifer.lee@company.com', '+8801701234567', 'IT', 'Backend Developer', '1993-06-20', '2021-09-05', 68000, 'Dhaka, Tejgaon', NOW(), NOW(), 1)
            ";
            db.Database.ExecuteSqlRaw(seedSql);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error seeding employees: {ex.Message}");
    }
}

app.UseMiddleware<FirebaseAuthenticationMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new {
    message = "Employee Management API",
    status = "running",
    version = "1.0.0",
    endpoints = new[] {
        "/api/auth/register",
        "/api/auth/login",
        "/api/auth/logout",
        "/api/auth/me",
        "/api/employees"
    }
})).AllowAnonymous();

app.MapModules();

app.Run();
