using System.Reflection;
using AppointmentMicroservice.Entities;

var builder = WebApplication.CreateBuilder(args);

// Add controllers to the service collection
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Ensure the Cosmos DB database is created
using var context = new CosmosDbContext();
await context.Database.EnsureCreatedAsync();
// Register CosmosDbContext with the dependency injection container
builder.Services.AddDbContext<CosmosDbContext>();
builder.Services.AddScoped<CosmosDbContext>();
// Register MediatR for handling CQRS (Command Query Responsibility Segregation) patterns
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
// Register HttpClient for making HTTP requests
builder.Services.AddHttpClient();
// Register HttpContextAccessor to access the current HTTP context
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}
// Redirect HTTP requests to HTTPS
app.UseHttpsRedirection();
// Enable authentication middleware
app.UseAuthentication();
// Enable authorization middleware
app.UseAuthorization();
// Enable routing middleware
app.UseRouting();
// Map controller routes
app.MapControllers();
// Run the application asynchronously
await app.RunAsync();



