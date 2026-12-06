using Farm.Api.Auth;
using Farm.Business;
using Farm.Data.InMemory;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFarmBusiness(builder.Configuration);

if (builder.Configuration["Data:Provider"] == "InMemory")
{
    builder.Services.AddInMemoryFarmData();
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("LocalDevelopment", policy =>
    {
        policy.WithOrigins("http://localhost:3001")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("LocalDevelopment");

app.MapGet("/", () => "Hello World!");
app.MapAdminLogin();

app.Run();

public partial class Program;
