using GestaoVital.Models;
using GestaoVital.Abstractions;
using GestaoVital.Entities;
using GestaoVital.Persistence;
using GestaoVital.Forecasting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var localSettings = new ConfigurationBuilder()
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true)
    .Build();
var connection = builder.Configuration.GetConnectionString("MySql")
    ?? localSettings.GetConnectionString("MySql")
    ?? "Server=127.0.0.1;Port=3308;Database=gestaovital_v2;User=app;Password=local-app-change-me";
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? localSettings["Jwt:Key"]
    ?? "local-development-signing-key-change-before-deploy-12345";
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo
{
    Title = "GestaoVital API",
    Version = "v1",
    Description = "API para gerenciamento do sistema GestaoVital."
}));
builder.Services.AddScoped<IInventoryService, EfInventoryService>();
builder.Services.AddScoped<IInventoryAnalyticsService, InventoryAnalyticsService>();
builder.Services.AddSingleton<SsaConsumptionForecaster>();
builder.Services.AddDbContext<HospitalDbContext>(options => options.UseMySql(connection, ServerVersion.AutoDetect(connection)));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.WithOrigins(builder.Configuration["FrontendOrigin"] ?? "http://localhost:4200").AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options => options.TokenValidationParameters = new() { ValidateIssuer = false, ValidateAudience = false, ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), ClockSkew = TimeSpan.FromSeconds(30) });
builder.Services.AddAuthorization(options => { options.AddPolicy("farmacia", policy => policy.RequireRole("farmacia", "gestao")); options.AddPolicy("gestao", policy => policy.RequireRole("gestao")); });

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = string.Empty;
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "GestaoVital API v1");
});
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (Exception exception)
    {
        app.Logger.LogError(exception, "Request failed: {CorrelationId}", context.TraceIdentifier);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { erro = new { codigo = "ERRO_INTERNO", mensagem = "Falha ao processar solicitação.", correlacaoId = context.TraceIdentifier } });
    }
});
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment() && !await db.Users.AnyAsync())
    {
        db.Users.Add(new AppUser { Name = "Admin local", Email = "admin@gestaovital.local", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"), Role = "gestao", Status = "ATIVO" });
        await db.SaveChangesAsync();
    }
    if (app.Environment.IsDevelopment())
    {
        var catalog = new (string Name, string Ingredient, string Presentation, int Minimum, string Unit)[]
        {
            ("Dipirona 500 mg","Dipirona sódica","Comprimido",100,"comprimidos"),
            ("Paracetamol 750 mg","Paracetamol","Comprimido",100,"comprimidos"),
            ("Amoxicilina 500 mg","Amoxicilina","Cápsula",100,"cápsulas"),
            ("Ibuprofeno 600 mg","Ibuprofeno","Comprimido",60,"comprimidos"),
            ("Omeprazol 20 mg","Omeprazol","Cápsula",50,"cápsulas"),
            ("Losartana 50 mg","Losartana potássica","Comprimido",150,"comprimidos"),
            ("Dexametasona 4 mg/mL","Dexametasona","Ampola",100,"ampolas"),
            ("Morfina 10 mg/mL","Sulfato de morfina","Ampola",40,"ampolas"),
            ("Diazepam 10 mg","Diazepam","Comprimido",20,"comprimidos"),
            ("Soro fisiológico 0,9%","Cloreto de sódio","Frasco 500 mL",50,"frascos"),
            ("Insulina NPH","Insulina humana NPH","Frasco",200,"frascos"),
            ("Ceftriaxona 1 g","Ceftriaxona sódica","Frasco-ampola",100,"frascos-ampola")
        };
        var existingNames = await db.Medicines.Select(m => m.Name).ToListAsync();
        foreach (var item in catalog.Where(item => !existingNames.Contains(item.Name)))
            db.Medicines.Add(new Medicine { Name=item.Name, Ingredient=item.Ingredient, Presentation=item.Presentation, Minimum=item.Minimum, Unit=item.Unit });
        await db.SaveChangesAsync();
        var medicines = await db.Medicines.OrderBy(m => m.Id).ToListAsync();
        var existingLotMedicines = await db.Lots.Select(l => l.MedicineId).ToListAsync();
        var quantities = new[] {320, 0, 210, 90, 80, 400, 150, 60, 15, 45, 500, 12};
        var locations = new[] {"Prateleira A1", "Prateleira A2", "Prateleira A3", "Prateleira B1", "Prateleira B2", "Prateleira C1", "Armário A1", "Armário controlados", "Armário controlados", "Almoxarifado", "Geladeira", "Prateleira C2"};
        for (var index = 0; index < medicines.Count; index++)
            if (!existingLotMedicines.Contains(medicines[index].Id)) db.Lots.Add(new StockLot { MedicineId=medicines[index].Id, Code=$"DEMO-{medicines[index].Id:000}", Expiry=DateOnly.FromDateTime(DateTime.Today.AddMonths(8+index)), Quantity=quantities[index % quantities.Length], Location=locations[index % locations.Length] });
        await db.SaveChangesAsync();
    }
}

app.Run();
