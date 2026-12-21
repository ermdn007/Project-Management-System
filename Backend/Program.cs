using System.Text;
using System.Text.Json;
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
        new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new ApiErrorBody("request.invalid", "Invalid request.")
        {
            Fields = context.ModelState.Where(entry => entry.Value?.Errors.Count > 0).Select(entry => entry.Key).ToArray(),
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

        // B-05: eskiden ek indirmede token adresteki ?access_token= ile kabul ediliyordu (adres geçmişe ve
        // günlüklere düşer). Kaldırıldı: arayüz ekleri Authorization başlığıyla indirip Blob olarak gösterir.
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

// Güvenlik başlıkları Swagger'dan ÖNCE: Swagger belgesi isteği kısa devre yaptığı için sonra gelirse
// swagger.json başlıksız kalır (ZAP: X-Content-Type-Options eksik).
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// HSTS yalnızca HTTPS isteklerinde gönderilir ve geliştirmede kapalıdır (localhost'a yapışmasın).
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseExceptionHandler(handler =>
{
    var errorJsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
    handler.Run(context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (ApiErrorMapper.TryMap(exception, out var statusCode, out var body))
        {
            context.Response.StatusCode = statusCode;
            return body is null ? Task.CompletedTask : context.Response.WriteAsJsonAsync(body, errorJsonOptions);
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
