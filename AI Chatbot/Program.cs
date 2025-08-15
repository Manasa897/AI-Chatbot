using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Add MVC controllers (our ChatController lives here)
builder.Services.AddControllers();

// Swagger (handy for testing your /chat endpoint)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Serve wwwroot/index.html at the site root
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();  // maps /chat (from ChatController)

app.Run();