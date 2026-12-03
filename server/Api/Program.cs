using Api;
using Infrastructure;
using LinqToDB;

var builder = WebApplication.CreateBuilder(args);

// DB min user secrets ala el PC, w min fly secrets online
var connectionString = builder.Configuration["DB"] ?? throw new InvalidOperationException("Set DB to a PostgreSQL connection string");
var dataOptions = new DataOptions<HolidayDb>(new DataOptions().UsePostgreSQL(connectionString));
builder.Services.AddScoped<HolidayDb>(_ => new HolidayDb(dataOptions));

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
