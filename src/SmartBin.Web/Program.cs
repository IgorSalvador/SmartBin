using Microsoft.EntityFrameworkCore;
using SmartBin.Web.Data;
using SmartBin.Web.Mqtt;
using SmartBin.Web.Options;
using SmartBin.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Permite sobrescrever configurações via variáveis de ambiente.
// Exemplo: SMARTBIN_ConnectionStrings__DefaultConnection
// Exemplo: SMARTBIN_Mqtt__Host
builder.Configuration.AddEnvironmentVariables(prefix: "SMARTBIN_");

builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<MqttOptions>(builder.Configuration.GetSection(MqttOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não configurada.");

builder.Services.AddDbContext<SmartBinDbContext>(options =>
{
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
});

builder.Services.AddScoped<BinMeasurementIngestionService>();
builder.Services.AddHostedService<MqttSubscriberHostedService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCors", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SmartBinDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseRouting();
app.UseCors("DefaultCors");

app.MapControllers();
app.MapRazorPages();
app.MapGet("/", (HttpContext context) =>
{
    return Results.Redirect($"{context.Request.PathBase}/dashboard");
});

app.Run();
