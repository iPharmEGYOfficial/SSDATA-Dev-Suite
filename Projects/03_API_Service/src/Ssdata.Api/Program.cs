using Ssdata.Api.Repositories;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DevSqlConnection")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=.\\SSDATA_DEV;Database=SOFTECHDB9_DEV;User Id=sa;Password=StrongDevPass_2026!;TrustServerCertificate=True;";

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<ItemLookupRepository>(_ => new ItemLookupRepository(connectionString));
builder.Services.AddScoped<InventoryDetailsRepository>(_ => new InventoryDetailsRepository(connectionString));

builder.Services.AddCors(options =>
{
    options.AddPolicy("DevLocalPolicy", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("DevLocalPolicy");
app.UseAuthorization();
app.MapControllers();

app.Run();
