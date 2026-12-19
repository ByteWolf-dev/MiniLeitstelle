using System.Text.Json.Serialization;
using FluentValidation;
using Leitstelle.Core.Database;
using Leitstelle.Core.Dtos;
using Leitstelle.Core.Routing;
using Leitstelle.Core.Services;
using Leitstelle.Web.Authentication;
using Leitstelle.Web.Dtos;
using Leitstelle.Web.ErrorHandling;
using Leitstelle.Web.Validators;
using Leitstelle.Web.Workers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

if (args is ["hash", var password])
{
    Console.WriteLine(new PasswordHasher<string>().HashPassword("", password));
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDb>(options => options.UseSqlServer(builder.Configuration["Database"]));

builder.Services.AddHttpClient<IRouteService, OsrmRouteService>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["RouteService"]!);
    http.Timeout = TimeSpan.FromSeconds(3);
    http.DefaultRequestHeaders.UserAgent.ParseAdd("LeitstelleMini/1.0");
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DispatchService>();
builder.Services.AddScoped<SimulationService>();
builder.Services.AddScoped<StatisticsService>();
builder.Services.AddScoped<ShiftService>();
builder.Services.AddSingleton<SystemCounter>();
builder.Services.AddScoped<IValidator<NewEmergency>, NewEmergencyValidator>();
builder.Services.AddScoped<IValidator<ShiftInput>, ShiftInputValidator>();

if (builder.Configuration["Simulation"] != "off")
    builder.Services.AddHostedService<SimulationWorker>();

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

if (string.IsNullOrEmpty(builder.Configuration["Login:User"]) || string.IsNullOrEmpty(builder.Configuration["Login:PasswordHash"]))
    throw new InvalidOperationException("Please set Login:User and Login:PasswordHash.");

builder.Services.AddAuthentication("Basic").AddScheme<AuthenticationSchemeOptions, BasicAuthHandler>("Basic", null);
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddExceptionHandler<ErrorHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    db.Database.EnsureCreated();

    var clock = app.Services.GetRequiredService<TimeProvider>();
    if (app.Configuration["TestData"] == "on")
        TestData.Fill(db, DateOnly.FromDateTime(clock.GetLocalNow().DateTime), clock.GetUtcNow().UtcDateTime);
}

app.Use(async (context, next) =>
{
    context.RequestServices.GetRequiredService<SystemCounter>().CountRequest();
    await next();
});
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.Run();
