using AuthenticationMicroservice.Entities;

var builder = WebApplication.CreateBuilder(args);

using var context = new CosmosDbContext();
await context.Database.EnsureCreatedAsync();
builder.Services.AddDbContext<CosmosDbContext>();
builder.Services.AddScoped<CosmosDbContext>();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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
