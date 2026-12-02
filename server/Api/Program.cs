using Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApiDocument(settings => settings.Title = "Holiday API");
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

// swagger shaghal online kaman, ashan el assessors yjarrbu el API
app.UseOpenApi();
app.UseSwaggerUi();

app.MapControllers();

app.Run();
