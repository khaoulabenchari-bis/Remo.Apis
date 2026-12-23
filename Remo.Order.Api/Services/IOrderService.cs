using Remo.Shared;

namespace Remo.Order.Api.Services
{
    public interface IOrderService
    {
        Task SendOrderAsync(OrderModel order, CancellationToken cancellationToken = default);
    }
}
