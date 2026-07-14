using ImageStorage.API.Infrastructure.Configuration;
using ImageStorage.API.Infrastructure.Data;
using ImageStorage.API.Services;
using ImageStorage.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

using AppSupabaseOptions = ImageStorage.API.Infrastructure.Configuration.SupabaseOptions;

var builder = WebApplication.CreateBuilder(args);

// ─── Configuration ────────────────────────────────────────────────────────────
var supabaseCfg = builder.Configuration
    .GetSection(AppSupabaseOptions.SectionName)
    .Get<AppSupabaseOptions>()
    ?? throw new InvalidOperationException("Supabase configuration section is missing.");

builder.Services.Configure<AppSupabaseOptions>(
    builder.Configuration.GetSection(AppSupabaseOptions.SectionName));

builder.Services.Configure<ImageUploadOptions>(
    builder.Configuration.GetSection(ImageUploadOptions.SectionName));

// ─── Database (EF Core → Supabase PostgreSQL) ─────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(opts =>
    opts.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ─── Supabase Client ──────────────────────────────────────────────────────────
builder.Services.AddSingleton(_ => new Supabase.Client(
    supabaseCfg.Url,
    supabaseCfg.ServiceRoleKey,
    new Supabase.SupabaseOptions
    {
        AutoRefreshToken = false,
        AutoConnectRealtime = false
    }));

builder.Services.AddHostedService<SupabaseInitializer>();

// ─── Application Services ─────────────────────────────────────────────────────
builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddScoped<SupabaseStorageService>();
builder.Services.AddScoped<ImageProcessingService>();

// ─── CORS ─────────────────────────────────────────────────────────────────────
builder.Services.AddCors(opts =>
    opts.AddPolicy("AngularApp", policy =>
        policy.WithOrigins("http://localhost:4200", "https://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()));

// ─── Controllers ──────────────────────────────────────────────────────────────
builder.Services.AddControllers();

// ─── Swagger ──────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Image Storage API",
        Version = "v1",
        Description = "Scalable image upload and storage service backed by Supabase"
    });
});

// ─── File upload size limit ────────────────────────────────────────────────────
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(opts =>
{
    opts.MultipartBodyLengthLimit = 10L * 1024 * 1024; // 10 MB
});

var app = builder.Build();

// ─── Middleware Pipeline ───────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Image Storage API v1"));
}

app.UseHttpsRedirection();
app.UseCors("AngularApp");
app.MapControllers();

app.Run();

// ─── Supabase client initializer ─────────────────────────────────────────────
public class SupabaseInitializer : IHostedService
{
    private readonly Supabase.Client _supabase;
    private readonly ILogger<SupabaseInitializer> _logger;

    public SupabaseInitializer(Supabase.Client supabase, ILogger<SupabaseInitializer> logger)
    {
        _supabase = supabase;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await _supabase.InitializeAsync();
        _logger.LogInformation("Supabase client initialized.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
