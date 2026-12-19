using Fiap.Users.Api.Services.IoC;
using Fiap.Users.Api.Services.Middlewares;
using Fiap.Users.Infra.Data.EntityFramework;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

string? sqliteUrl = Environment.GetEnvironmentVariable("SQLITE_URL");

var connectionString = string.Empty;

if (!string.IsNullOrEmpty(sqliteUrl))
{
  connectionString = sqliteUrl;
}
else
{
  var caminhoBancoLocal = Directory.GetCurrentDirectory().Replace("Fiap.Users.Api", "Fiap.Users.Infra");
  connectionString = builder.Configuration.GetConnectionString("DefaultConnection")?.Replace("{AppDir}", $"{caminhoBancoLocal}");
}

builder.Services.AddDbContext<Contexto>(options => options.UseSqlite(connectionString));

builder.Services.AddControllers().AddJsonOptions(options =>
{
  options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();

#region Swagger



builder.Services.AddSwaggerGen(options =>
{
  var generalInfo = new
  {
    Title = "Api - Usuários",
    Description = "Api responsável por cadastro, autenticação (geração de token JWT) e autorização de usuários. ",
    Contact = new Microsoft.OpenApi.Models.OpenApiContact
    {
      Name = "Time Fiap",
      Email = "timefiap@fiap.com.br"
    }
  };

  // Definição da Versão 1 
  options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
  {
    Title = generalInfo.Title,
    Version = "v1",
    Description = generalInfo.Description,
    Contact = generalInfo.Contact
  });

  // Definição da Versão 2 
  options.SwaggerDoc("v2", new Microsoft.OpenApi.Models.OpenApiInfo
  {
    Title = generalInfo.Title,
    Version = "v2",
    Description = generalInfo.Description,
    Contact = generalInfo.Contact
  });

  options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
  {
    Name = "Authorization",
    Type = SecuritySchemeType.ApiKey,
    Scheme = "Bearer",
    BearerFormat = "JWT",
    In = ParameterLocation.Header,
    Description = "Insira o token JWT desta forma: Bearer seu_token_aqui"
  });

  options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

#endregion

#region [JWT] 
var jwtKey = builder.Configuration["Jwt:Key"]?.Length > 0 ? builder.Configuration["Jwt:Key"] : "A506DE7F-4EAC-4F2E-B8CF-0B67D8696117";
var jwtIssuer = builder.Configuration["Jwt:Issuer"];

builder.Services.AddAuthentication(options =>
{
  options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
  options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
  options.RequireHttpsMetadata = false;
  options.SaveToken = true;
  options.TokenValidationParameters = new TokenValidationParameters
  {
    ValidateIssuer = true,
    ValidateAudience = false,
    ValidateLifetime = true,
    ValidateIssuerSigningKey = true,
    ValidIssuer = jwtIssuer,
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
  };
});

builder.Services.AddAuthorization(options =>
{
  options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
});

#endregion

builder.Services.RegisterDependencies(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();


app.UseSwagger();
app.UseSwaggerUI(options =>
{
  options.SwaggerEndpoint("/swagger/v1/swagger.json", "Api - Fiap Games v1");
  options.SwaggerEndpoint("/swagger/v2/swagger.json", "Api - Fiap Games v2");
});


app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
