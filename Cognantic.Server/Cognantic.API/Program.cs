using Cognantic.API.BackgroundServices;
using Cognantic.API.Services;
using Cognantic.Application.Common.Interfaces;   // IEmailService
using Cognantic.Infrastructure.Persistence;
using Cognantic.Infrastructure.Services;          // EmailSettings + SmtpEmailService
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Database
builder.Services.AddDbContext<CognanticDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ICognanticDbContext>(provider =>
       provider.GetRequiredService<CognanticDbContext>());


// 2. Email — binds appsettings "Email" section to Infrastructure.Services.EmailSettings
//    (NOT Application.Common.EmailSettings — that class no longer exists)
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("Email"));

// Register the concrete implementation against the Application interface
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddHttpClient<ZoomService>();
builder.Services.AddHostedService<MeetLinkDispatcher>();


// 3. MediatR
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(
        typeof(Cognantic.Application.Features.Auth.LoginHandler).Assembly));

// 4. Controllers + camelCase JSON
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
        opts.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 5. CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowViteApp", policy =>
        policy.WithOrigins(
                "http://localhost:5173",
                "https://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Cognantic API v1"));
}

app.UseCors("AllowViteApp");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();