using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SentimentFeedbackApi.Data;
using SentimentFeedbackApi.Models;
using SentimentFeedbackApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste your JWT token. Swagger adds the Bearer prefix."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")
                      ?? "Data Source=sentimentfeedback.db"));

builder.Services.AddAutoMapper(_ => { }, typeof(Program).Assembly);
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddHttpClient<ISentimentAiService, SentimentAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(45);
});

var jwtKey = builder.Configuration["Jwt:Key"] ?? "ThisIsAVeryLongAndSecureSecretKeyForLabPurposesOnly123!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SentimentFeedbackApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "SentimentDashboardUI";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorClient", policy =>
    {
        policy.WithOrigins(
                "http://localhost:5160",
                "https://localhost:7160",
                "http://127.0.0.1:5160",
                "https://127.0.0.1:7160",
                "http://localhost:5034",
                "https://localhost:7114")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = 500,
            message = "An unexpected error occurred."
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.EnablePersistAuthorization();
    });
}

app.UseCors("BlazorClient");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger"));

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await context.Database.MigrateAsync();

    if (!context.FeedbackForms.Any())
    {
        context.FeedbackForms.AddRange(
            new FeedbackForm
            {
                Title = "Employee Experience Survey",
                Description = "Open-ended feedback about workplace culture and tools.",
                Department = "Human Resources",
                IsActive = true
            },
            new FeedbackForm
            {
                Title = "Customer Support Pulse",
                Description = "Collect customer comments after a support interaction.",
                Department = "Customer Service",
                IsActive = true
            });
        await context.SaveChangesAsync();
    }
}

app.Run();
