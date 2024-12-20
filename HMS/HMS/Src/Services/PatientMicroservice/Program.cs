using FluentValidation;
using FluentValidation.AspNetCore;
using System.Reflection;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;
using Common.Caching;
using DoctorClient;
using Common.APIService;
using PatientMicroservice.Commands;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
using var context = new CosmosDbContext();
await context.Database.EnsureCreatedAsync();
builder.Services.AddDbContext<CosmosDbContext>();
builder.Services.AddScoped<CosmosDbContext>();
builder.Services.AddMemoryCache();
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
    cfg.RegisterServicesFromAssembly(typeof(PatientRepository).Assembly);
});
builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
builder.Services.AddScoped<IApiService, ApiService>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddFluentValidationClientsideAdapters();
builder.Services.AddValidatorsFromAssembly(typeof(UpsertPatientCommandValidator).Assembly);
builder.Services.AddValidatorsFromAssembly(typeof(AddMedicalRecordCommandValidator).Assembly);
builder.Services.AddValidatorsFromAssembly(typeof(AddPrescriptionCommandValidator).Assembly);
builder.Services.AddValidatorsFromAssembly(typeof(DeletePatientCommandValidator).Assembly);
builder.Services.AddAutoMapper(typeof(MappingProfile));
builder.Services.AddScoped<ICacheService, CacheService>();
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:Configuration"];
    options.InstanceName = builder.Configuration["Redis:InstanceName"];
});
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
app.UseRouting();
app.MapControllers();

await app.RunAsync();


