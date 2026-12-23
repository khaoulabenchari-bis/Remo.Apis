using Azure.Messaging.ServiceBus;
using System.Text.Json;

namespace Remo.Order.Api.Services
{
    public class QueueService : IQueueService
    {
        private readonly ServiceBusClient _client;
        private readonly ILogger<QueueService> _logger;

        public QueueService(ServiceBusClient client, ILogger<QueueService> logger)
        {
            _client = client;
            _logger = logger;
        }

        public async Task SendMessageAsync<T>(T serviceBusMessage, string queueName, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(serviceBusMessage);
            ArgumentException.ThrowIfNullOrWhiteSpace(queueName);

            var message = new ServiceBusMessage(JsonSerializer.Serialize(serviceBusMessage))
            {
                ContentType = "application/json",
                MessageId = Guid.NewGuid().ToString()
            };

            try
            {
                await using var sender = _client.CreateSender(queueName);
                await sender.SendMessageAsync(message, cancellationToken);
                _logger.LogInformation("Message {MessageId} sent to queue {QueueName}", message.MessageId, queueName);
            }
            catch (ServiceBusException ex)
            {
                _logger.LogError(ex, "Failed to send message to queue {QueueName}", queueName);
                throw;
            }
        }
    }
}
