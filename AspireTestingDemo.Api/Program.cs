using AspireTestingDemo.Api.Apis;
using AspireTestingDemo.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<ApiContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("db")));
builder.EnrichSqlServerDbContext<ApiContext>();

var app = builder.Build();
app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // run DB migrations
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<ApiContext>();
    await context.Database.MigrateAsync();
}

app.UseHttpsRedirection();

app.MapGroup("api")
    .MapTodoApi();

app.Run();
