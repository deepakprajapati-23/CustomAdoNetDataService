using CustomAdoNetDataService.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ProductRepository>();

var app = builder.Build();
app.MapControllers();
app.Run();
