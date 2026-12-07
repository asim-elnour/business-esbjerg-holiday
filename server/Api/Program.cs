using System.Text;
using Api;
using Infrastructure;
using LinqToDB;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using NSwag;
using Service;

var builder = WebApplication.CreateBuilder(args);

// DB min user secrets ala el PC, w min fly secrets online
var connectionString = builder.Configuration["DB"] ?? throw new InvalidOperationException("Set DB to a PostgreSQL connection string");
var dataOptions = new DataOptions<HolidayDb>(new DataOptions().UsePostgreSQL(connectionString));
builder.Services.AddScoped<HolidayDb>(_ => new HolidayDb(dataOptions));

// el miftah elli bnwaqqe fih el tokens sirr kaman, mitl el DB
var jwtSecret = builder.Configuration["JwtSecret"] ?? throw new InvalidOperationException("Set JwtSecret to at least 32 random characters");
builder.Services.AddScoped<IPasswordHasher, Argon2PasswordHasher>();
builder.Services.AddScoped<ITokenService>(_ => new JwtTokenService(jwtSecret));
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<HolidayService>();

// saa wahde lal app kollo, w el tests bihuttu saa mawqufa makanha
builder.Services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

// kol talab bijib el token bil header, w hon bnfhas min wen ija w innu lissa sahih
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = JwtTokenService.Issuer,
            ValidateAudience = true,
            ValidAudience = JwtTokenService.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

// kol endpoint bidu login, illa elli alei [AllowAnonymous]
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

// el client ala address tani, fa el API bitsammi el addresses el masmuha; bil settings ashan online btitghayyar
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.AddControllers();
builder.Services.AddOpenApiDocument(settings =>
{
    settings.Title = "Holiday API";
    settings.SchemaSettings.SchemaProcessors.Add(new RequireNotNullableSchemaProcessor());

    // zirr Authorize bi swagger, ashan nhutt el token w njarreb el endpoints
    settings.AddSecurity("Bearer", [], new OpenApiSecurityScheme
    {
        Type = OpenApiSecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// awwal system owner min el secrets, lamma el app tibda
using (var scope = app.Services.CreateScope())
{
    var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
    await auth.CreateFirstOwner(app.Configuration["OwnerEmail"], app.Configuration["OwnerPassword"]);
}

app.UseExceptionHandler();

// swagger shaghal online kaman, ashan el assessors yjarrbu el API
app.UseOpenApi();
app.UseSwaggerUi();

// el browser bisaal awwal (OPTIONS) bala token, fa el CORS qabl fahs el login
app.UseCors("AllowFrontend");

// baad swagger, ashan safhat swagger nafsha ma tutlub login
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
