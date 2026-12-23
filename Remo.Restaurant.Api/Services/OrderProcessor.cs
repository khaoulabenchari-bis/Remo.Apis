using Azure.Messaging.ServiceBus;
using Remo.Shared;
using System.Text.Json;

namespace Remo.Restaurant.Api.Services
{
    /// <summary>
    /// Receives orders from the orders queue, prepares them and forwards them to the delivery queue.
    /// </summary>
    public class OrderProcessor : BackgroundService
    {
        private readonly ServiceBusClient _client;
        private readonly ILogger<OrderProcessor> _logger;
        private readonly string _ordersQueue;
        private readonly string _deliveryQueue;

        public OrderProcessor(ServiceBusClient client, IConfiguration configuration, ILogger<OrderProcessor> logger)
        {
            _client = client;
            _logger = logger;
            _ordersQueue = configuration["ServiceBus:OrdersQueue"] ?? "orders";
            _deliveryQueue = configuration["ServiceBus:DeliveryQueue"] ?? "deliveries";
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await using var sender = _client.CreateSender(_deliveryQueue);
            await using var processor = _client.CreateProcessor(_ordersQueue, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 4
            });

            processor.ProcessMessageAsync += args => HandleMessageAsync(args, sender);
            processor.ProcessErrorAsync += args =>
            {
                _logger.LogError(args.Exception, "Service Bus error. Source: {Source}, Entity: {Entity}",
                    args.ErrorSource, args.EntityPath);
                return Task.CompletedTask;
            };

            await processor.StartProcessingAsync(stoppingToken);
            _logger.LogInformation("Listening for orders on queue {Queue}", _ordersQueue);

            try
            {
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // shutting down
            }

            await processor.StopProcessingAsync(CancellationToken.None);
        }

        private async Task HandleMessageAsync(ProcessMessageEventArgs args, ServiceBusSender sender)
        {
            OrderModel? order;
            try
            {
                order = args.Message.Body.ToObjectFromJson<OrderModel>(new JsonSerializerOptions(JsonSerializerDefaults.Web));
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Invalid order message {MessageId}", args.Message.MessageId);
                await args.DeadLetterMessageAsync(args.Message, "InvalidPayload", ex.Message, args.CancellationToken);
                return;
            }

            if (order is null)
            {
                await args.DeadLetterMessageAsync(args.Message, "EmptyPayload", cancellationToken: args.CancellationToken);
                return;
            }

            try
            {
                _logger.LogInformation("Preparing order {OrderId}: {Title}", order.Id, order.Title);

                var delivery = new DeliveryModel
                {
                    OrderId = order.Id,
                    Title = order.Title,
                    Price = order.Price,
                    PreparedAt = DateTimeOffset.UtcNow
                };

                var deliveryMessage = new ServiceBusMessage(JsonSerializer.Serialize(delivery))
                {
                    ContentType = "application/json",
                    MessageId = $"delivery-{order.Id}",
                    CorrelationId = args.Message.MessageId
                };

                await sender.SendMessageAsync(deliveryMessage, args.CancellationToken);
                await args.CompleteMessageAsync(args.Message, args.CancellationToken);

                _logger.LogInformation("Order {OrderId} sent to delivery queue {Queue}", order.Id, _deliveryQueue);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Failed to process order {OrderId}; message will be retried", order.Id);
                await args.AbandonMessageAsync(args.Message, cancellationToken: args.CancellationToken);
            }
        }
    }
}
