namespace Remo.Order.Api.Services
{
    public interface IQueueService
    {
        Task SendMessageAsync<T>(T serviceBusMessage, string queueName, CancellationToken cancellationToken = default);
    }
}
