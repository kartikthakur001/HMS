using FluentValidation;
using FluentValidation.AspNetCore;
using System.Reflection;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Interfaces;
using PatientClient;
using Common.Caching;
using DoctorClient;
using Common.APIService;
using AppointmentMicroservice.Commands;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
using var context = new CosmosDbContext();
await context.Database.EnsureCreatedAsync();
builder.Services.AddDbContext<CosmosDbContext>();
builder.Services.AddScoped<CosmosDbContext>();
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AppointmentRepository).Assembly));
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<ICacheService, CacheService>();
builder.Services.AddScoped<IPatientServiceClient, PatientServiceClient>();
builder.Services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
builder.Services.AddScoped<IApiService, ApiService>();
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddFluentValidationClientsideAdapters();
builder.Services.AddValidatorsFromAssembly(typeof(UpsertAppointmentCommandValidator).Assembly);
builder.Services.AddValidatorsFromAssembly(typeof(DeleteAppointmentCommandValidator).Assembly);


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
//app.UseMiddleware<CacheMiddleware>();
app.UseRouting();
app.MapControllers();

app.Run();




//builder.Services.AddSingleton<ICacheService, CacheService>();
//builder.Services.AddMemoryCache();
//builder.Services.AddLazyCache();


