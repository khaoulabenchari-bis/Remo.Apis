using Remo.Shared;

namespace Remo.Order.Api.Services
{
    public class OrderService : IOrderService
    {
        private readonly IQueueService _queueService;
        private readonly string _queueName;

        public OrderService(IQueueService queueService, IConfiguration configuration)
        {
            _queueService = queueService;
            _queueName = configuration["ServiceBus:OrdersQueue"] ?? "orders";
        }

        public Task SendOrderAsync(OrderModel order, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(order);
            return _queueService.SendMessageAsync(order, _queueName, cancellationToken);
        }
    }
}
