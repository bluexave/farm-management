using Farm.Api.Auth;
using Farm.Business;
using Farm.Data.InMemory;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFarmBusiness(builder.Configuration);

if (builder.Configuration["Data:Provider"] == "InMemory")
{
    builder.Services.AddInMemoryFarmData();
}

var app = builder.Build();

app.MapGet("/", () => "Hello World!");
app.MapAdminLogin();

app.Run();

public partial class Program;
