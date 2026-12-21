using System.Text;
using System.Text.Json.Serialization;
using Backend.Common;
using Backend.Data;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.CustomTable;
using Backend.Modules.Notifications;
using Backend.Modules.RoutineWorkLog;
using Backend.Modules.Tasks;
using Backend.Modules.TaskNotes;
using Backend.Modules.Tags;
using Backend.Modules.Reports;
using Backend.Modules.Trash;
using Backend.Modules.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// B-06: "Server: Kestrel" başlığı sunucu yazılımını gereksiz yere açık eder.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // B-11: varsayılan 400 yanıtı iç sınıf adlarını ve JSON ayrıştırıcı ayrıntılarını (ör. "Backend.Modules.Tasks.
    // CreateTaskRequest", satır/bayt konumu) istemciye döker. Yalnızca hatalı alan adları ve genel bir mesaj dönülür.
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
        new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
        {
            message = "Geçersiz istek.",
            fields = context.ModelState.Where(entry => entry.Value?.Errors.Count > 0).Select(entry => entry.Key).ToArray(),
        }));
builder.Services.AddSwaggerGen();

// "Sqlite" (default, local dev) or "Postgres" (institutional deployment — needs real
// concurrent-write support that a single-writer SQLite file can't give under multi-user load).
var databaseProvider = builder.Configuration["Database:Provider"] ?? "Sqlite";
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("Default");
    if (databaseProvider == "Postgres")
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        options.UseSqlite(connectionString);
    }
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TasksService>();
builder.Services.AddScoped<StatusesService>();
builder.Services.AddScoped<CustomTableService>();
builder.Services.AddScoped<RoutineWorkLogService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ActivityLogService>();
builder.Services.AddScoped<TrashService>();
builder.Services.AddScoped<TaskNoteService>();
builder.Services.AddScoped<TaskGeneralNoteService>();
builder.Services.AddScoped<TagsService>();
builder.Services.AddScoped<ReportsService>();
builder.Services.AddSingleton<FileStorageService>();
builder.Services.AddHostedService<TrashCleanupService>();
builder.Services.AddHostedService<TemporaryPermissionService>();
builder.Services.AddHostedService<NotificationCleanupService>();

var jwtSection = builder.Configuration.GetSection("Jwt");
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Key"]!)),
        };

        // <img>/<video>/<a> tags can't send an Authorization header, so attachment
        // downloads accept the token via query string instead — scoped narrowly to
        // that one path pattern, every other endpoint still requires the header.
        options.Events = new JwtBearerEvents
        {
            // B-04: imza ve süre geçerli olsa bile kullanıcı kaydıyla karşılaştır (iptal + güncel rol).
            OnTokenValidated = async context =>
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var currentRole = await TokenRevocation.ValidateAsync(db, context.Principal!);
                if (currentRole is null)
                {
                    context.Fail("Token iptal edildi.");
                    return;
                }

                if (context.Principal!.Identity is System.Security.Claims.ClaimsIdentity identity)
                {
                    foreach (var claim in identity.FindAll(System.Security.Claims.ClaimTypes.Role).ToList())
                    {
                        identity.RemoveClaim(claim);
                    }

                    identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, currentRole.Value.ToString()));
                }
            },
            OnMessageReceived = context =>
            {
                if (context.Request.Path.Value?.Contains("/attachments/") == true &&
                    context.Request.Query.TryGetValue("access_token", out var token))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },
        };
    });
builder.Services.AddAuthorization();

// B-03: giriş ucunda kaba kuvvet denemelerini yavaşlatır. İstemci IP'si başına sabit pencere;
// IP başına sınırlandığı için bir saldırgan başkasının hesabını kilitleyemez (hesap kilidinin yan etkisi).
// Ters vekil (reverse proxy) arkasında IP'nin doğru okunması için ForwardedHeaders gerekir (dağıtımda eklenecek).
var loginPermitLimit = builder.Configuration.GetValue("RateLimit:LoginPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = loginPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
});

var frontendOrigin = builder.Configuration["Cors:FrontendOrigin"]!;
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(frontendOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// B-01: boş veritabanında ilk Admin yapılandırmadan (Bootstrap__AdminEmail / Bootstrap__AdminPassword,
// gerçek değerler user-secrets / ortam değişkeninde; git'e girmez) oluşturulur. Veritabanı şeması
// henüz yoksa (migration uygulanmamış) sessizce atlanır, uygulama açılışı bozulmaz.
using (var scope = app.Services.CreateScope())
{
    var bootstrapAuth = scope.ServiceProvider.GetRequiredService<AuthService>();
    try
    {
        var created = await bootstrapAuth.EnsureBootstrapAdminAsync(
            app.Configuration["Bootstrap:AdminEmail"], app.Configuration["Bootstrap:AdminPassword"]);
        if (created)
        {
            app.Logger.LogInformation("Bootstrap: ilk Admin hesabı oluşturuldu.");
        }
    }
    catch (Microsoft.Data.Sqlite.SqliteException ex)
    {
        app.Logger.LogWarning(ex, "Bootstrap atlandı: veritabanı şeması hazır değil (dotnet ef database update).");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<SecurityHeadersMiddleware>();

// HSTS yalnızca HTTPS isteklerinde gönderilir ve geliştirmede kapalıdır (localhost'a yapışmasın).
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseExceptionHandler(handler =>
{
    handler.Run(context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (exception is ForbiddenException)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        if (exception is ValidationException validationException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return context.Response.WriteAsJsonAsync(new { message = validationException.Message });
        }

        throw exception!;
    });
});

app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
