using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Entities;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);
using var context = new CosmosDbContext();
await context.Database.EnsureCreatedAsync();
builder.Services.AddDbContext<CosmosDbContext>();
builder.Services.AddTransient<CosmosDbContext>();
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddValidatorsFromAssembly(typeof(RegistorUserCommandValidator).Assembly);
builder.Services.AddValidatorsFromAssembly(typeof(ValidateUserValidator).Assembly);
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

app.MapControllers();

await app.RunAsync();
