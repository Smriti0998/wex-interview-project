using Microsoft.OpenApi.Models;
using WexPurchaseExchange.Api.Data;
using WexPurchaseExchange.Api.External;
using WexPurchaseExchange.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    var origins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
    options.AddPolicy("Frontend", policy => policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddSingleton<IDatabaseConnectionFactory, MySqlDatabaseConnectionFactory>();
builder.Services.AddScoped<IDatabaseInitializer, MySqlDatabaseInitializer>();
builder.Services.AddScoped<IPurchaseRepository, MySqlPurchaseRepository>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IPurchaseService, PurchaseService>();
builder.Services.AddScoped<IConversionService, ConversionService>();
builder.Services.AddControllers();
builder.Services.AddHttpClient<ITreasuryExchangeRateClient, TreasuryExchangeRateClient>(client =>
{
    var baseUrl = builder.Configuration["TreasuryApi:BaseUrl"]
        ?? "https://api.fiscaldata.treasury.gov/services/api/fiscal_service/";
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WEX Purchase Exchange API",
        Version = "v1"
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var databaseInitializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
    await databaseInitializer.InitializeAsync(CancellationToken.None);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Frontend");

app.MapControllers();

app.Run();

public partial class Program;
