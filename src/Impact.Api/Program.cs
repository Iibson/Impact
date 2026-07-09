using System.Reflection;
using System.Text.Json.Serialization;
using Impact.Api.Middleware;
using Impact.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ---------------------------------------------------------------
builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// Uniform RFC 7807 error bodies for every failure path.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Instance = ctx.HttpContext.Request.Path;
        ctx.ProblemDetails.Extensions["correlationId"] =
            ctx.HttpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Impact — WolneLektury API",
        Version = "v1",
        Description = "A paginated, filterable, cached REST facade over the wolnelektury.pl public API.",
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

builder.Services.AddHealthChecks();

// The WolneLektury integration: resilient client + hybrid cache + services.
builder.Services.AddWolneLekturyInfrastructure(builder.Configuration);

var app = builder.Build();

// ---- Pipeline ---------------------------------------------------------------
app.UseMiddleware<CorrelationIdMiddleware>();

// Translate unhandled exceptions into ProblemDetails responses.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = async context =>
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Detail = app.Environment.IsDevelopment() ? feature?.Error.Message : null,
            Instance = context.Request.Path,
        };
        problem.Extensions["correlationId"] =
            context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    },
});

app.UseStatusCodePages();

app.UseSwagger();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/swagger/v1/swagger.json", "Impact API v1");
    o.RoutePrefix = "swagger";
});

// Send the root to the interactive docs for convenience.
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

/// <summary>Exposed so the integration test host (WebApplicationFactory) can boot the app.</summary>
public partial class Program;
