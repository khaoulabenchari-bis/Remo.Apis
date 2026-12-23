using Remo.Order.Api.Services;
using Remo.Shared;
using Azure.Messaging.ServiceBus;
using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(_ =>
{
    var connectionString = builder.Configuration.GetConnectionString("ServiceBus")
        ?? throw new InvalidOperationException("ConnectionStrings:ServiceBus is not configured.");
    return new ServiceBusClient(connectionString);
});
builder.Services.AddSingleton<IQueueService, QueueService>();
builder.Services.AddSingleton<IOrderService, OrderService>();

builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/orders", async (OrderModel order, IOrderService orderService, CancellationToken ct) =>
{
    var results = new List<ValidationResult>();
    if (!Validator.TryValidateObject(order, new ValidationContext(order), results, validateAllProperties: true))
    {
        return Results.ValidationProblem(
            results.ToDictionary(r => r.MemberNames.FirstOrDefault() ?? "order", r => new[] { r.ErrorMessage ?? "Invalid value" }));
    }

    await orderService.SendOrderAsync(order, ct);
    return Results.Accepted(value: order);
})
.WithName("CreateOrder")
.Produces<OrderModel>(StatusCodes.Status202Accepted)
.ProducesValidationProblem();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
