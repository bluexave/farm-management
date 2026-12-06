using Farm.Api.Auth;
using Farm.Api.Employee;
using Farm.Business;
using Farm.Data.InMemory;
using Farm.Data.Models;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFarmBusiness(builder.Configuration);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<RoleType>()));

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
app.MapEmployeeEndpoints();

app.Run();

public partial class Program;
