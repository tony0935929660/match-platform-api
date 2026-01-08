using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.HttpOverrides;
using System.Reflection;
using System.Text;
using MatchPlatformApi.Data;
using MatchPlatformApi.Services;
using Hangfire;
using Hangfire.SqlServer;
using Hangfire.Dashboard;

var builder = WebApplication.CreateBuilder(args);

// 明確設定監聽的 URLs
builder.WebHost.UseUrls("http://0.0.0.0:8080");

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Match Platform API",
        Version = "v1",
        Description = "媒合平台的API文檔",
        Contact = new OpenApiContact
        {
            Name = "Match Platform Team",
        }
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n " +
                      "Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\n" +
                      "Example: \"Bearer 12345abcdef\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement()
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                },
                Scheme = "oauth2",
                Name = "Bearer",
                In = ParameterLocation.Header,
            },
            new List<string>()
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 設定 Hangfire
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection"), new SqlServerStorageOptions
    {
        CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
        SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
        QueuePollInterval = TimeSpan.Zero,
        UseRecommendedIsolationLevel = true,
        DisableGlobalLocks = true
    }));

// 新增 Hangfire 伺服器
builder.Services.AddHangfireServer();

builder.Services.AddHttpClient<ILineService, LineService>();
builder.Services.AddHttpClient<ILineNotificationService, LineNotificationService>();

builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<ILineService, LineService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IMatchService, MatchService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IMerchantService, MerchantService>();
builder.Services.AddScoped<ILineNotificationService, LineNotificationService>();
builder.Services.AddScoped<IMatchNotificationService, MatchNotificationService>();

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is not configured");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine($"JWT Authentication failed: {context.Exception.Message}");
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                Console.WriteLine("JWT Token validated successfully");
                var claims = context.Principal?.Claims.Select(x => $"{x.Type}: {x.Value}");
                Console.WriteLine($"Claims: {string.Join(", ", claims ?? new string[0])}");
                return Task.CompletedTask;
            },
            OnMessageReceived = context =>
            {
                var token = context.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();
                Console.WriteLine($"Received token: {(token != null ? token.Substring(0, Math.Min(20, token.Length)) : "null")}...");
                return Task.CompletedTask;
            }
        };

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSettings["Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });

    // 更嚴格的 CORS 策略
    options.AddPolicy("AllowSpecific", policy =>
    {
        policy.WithOrigins(
                "https://matchplatform-api.wittyriver-76108492.eastasia.azurecontainerapps.io"
              )
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

// 測試環境啟用 Swagger,正式環境也可選擇性啟用
if (app.Environment.IsDevelopment() || app.Environment.IsStaging() || app.Environment.IsProduction() || app.Environment.EnvironmentName == "Local")
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Match Platform API v1");
        c.RoutePrefix = "swagger";
    });
}

// 移除或註解這行，因為 Container Apps 已經處理 HTTPS
// app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

// 啟用 Hangfire Dashboard（必須在 UseAuthorization 之後）
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireAuthorizationFilter() }
});

app.MapControllers();

// 設定定時任務：每 30 分鐘檢查一次即將開始的比賽
RecurringJob.AddOrUpdate<IMatchNotificationService>(
    "send-upcoming-match-reminders",
    service => service.SendUpcomingMatchRemindersAsync(),
    "*/30 * * * *" // 每 30 分鐘執行一次
);

app.Run();

// Hangfire Dashboard 授權過濾器
public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        var environment = httpContext.RequestServices.GetService<IWebHostEnvironment>();
        var configuration = httpContext.RequestServices.GetService<IConfiguration>();

        // 開發和本地環境允許所有訪問
        if (environment?.IsDevelopment() == true || environment?.EnvironmentName == "Local")
        {
            return true;
        }

        // 生產環境：使用 JWT Token IsAdmin + IP 白名單雙重驗證
        
        // 驗證 1: 檢查 JWT Token 中的 IsAdmin claim
        var isAdmin = httpContext.User?.Claims
            .FirstOrDefault(c => c.Type == "IsAdmin")?.Value == "True";
        
        // 驗證 2: 檢查 IP 白名單
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();
        var allowedIps = configuration?.GetSection("Hangfire:AllowedIPs").Get<string[]>() 
            ?? new[] { "127.0.0.1", "::1" };
        var isAllowedIp = remoteIp != null && allowedIps.Contains(remoteIp);

        // 需要同時滿足 IsAdmin 和 IP 白名單
        if (isAdmin && isAllowedIp)
        {
            return true;
        }

        // 如果只有 IsAdmin 但不在白名單，記錄警告
        if (isAdmin && !isAllowedIp)
        {
            var logger = httpContext.RequestServices.GetService<ILogger<Program>>();
            logger?.LogWarning(
                "Hangfire Dashboard access denied for admin user from IP: {IP}", 
                remoteIp);
        }

        // 拒絕訪問
        return false;
    }
}