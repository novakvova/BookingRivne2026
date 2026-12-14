using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Quartz;
using System.Text;
using WebBooking.Abstract;
using WebBooking.Concrete;
using WebBooking.Data;
using WebBooking.Data.Entities.Identity;
using WebBooking.Filters;
using WebBooking.Jobs;
using WebBooking.Mappers;
using WebBooking.SMTP;
using WebBooking.Validators.Account;

var builder = WebApplication.CreateBuilder(args);

// ---------- База даних та Identity ----------
builder.Services.AddDbContext<BookingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("BookingConnection")));

builder.Services.AddIdentity<UserEntity, RoleEntity>(options =>
{
    // Складність пароля перевіряють FluentValidation-валідатори
    options.Password.RequireDigit = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 6;
    options.Password.RequiredUniqueChars = 1;
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<BookingDbContext>()
    .AddDefaultTokenProviders();

// ---------- JWT ----------
// Схема за замовчуванням (AddIdentity ставить cookie, тому перевизначаємо після нього)
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // Залишаємо claims з тими ж назвами, що в токені: id, email, roles
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
        NameClaimType = "email",
        RoleClaimType = "roles"
    };
});

// ---------- Сервіси ----------
builder.Services.AddHttpClient();
builder.Services.Configure<EmailConfiguration>(
    builder.Configuration.GetSection(EmailConfiguration.SectionName));

builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<ISmtpService, SmtpService>();
builder.Services.AddScoped<ISeedService, SeedService>();

// Мапери Mapperly без стану — один екземпляр на застосунок
builder.Services.AddSingleton<AccountMapper>();

// ---------- Quartz: seed (міграції, ролі, користувачі) один раз при старті ----------
builder.Services.AddQuartz(q =>
{
    q.AddJob<SeedDataJob>(j => j.WithIdentity(SeedDataJob.Key));
    q.AddTrigger(t => t
        .ForJob(SeedDataJob.Key)
        .WithIdentity($"{nameof(SeedDataJob)}-trigger")
        .StartNow());
});
// Під час зупинки застосунку чекаємо завершення задач
builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

// ---------- MVC + валідація ----------
builder.Services.AddControllers();

builder.Services.AddValidatorsFromAssemblyContaining<LoginModelValidator>();

builder.Services.Configure<MvcOptions>(options =>
{
    options.Filters.Add<ValidationFilter>();
});

// Вимикаємо стандартну 400-відповідь ModelState — помилки віддає ValidationFilter
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

// ---------- OpenAPI / Swagger з кнопкою Authorize ----------
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Name = "Authorization",
            Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\""
        };

        document.Security =
        [
            new OpenApiSecurityRequirement
            {
                { new OpenApiSecuritySchemeReference("Bearer"), [] }
            }
        ];

        document.SetReferenceHostDocument();
        return Task.CompletedTask;
    });
});

// ---------- CORS для React-клієнта ----------
const string reactCorsPolicy = "ReactClient";
var reactCorsOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(reactCorsPolicy, policy =>
    {
        policy.WithOrigins(reactCorsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// ---------- Статичні файли зображень ----------
var imagesDir = builder.Configuration["ImagesDir"] ?? "images";
var imagesPath = Path.Combine(Directory.GetCurrentDirectory(), imagesDir);
Directory.CreateDirectory(imagesPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(imagesPath),
    RequestPath = $"/{imagesDir}"
});

// ---------- Pipeline ----------
app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "v1");
});

app.UseCors(reactCorsPolicy);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
