namespace Remo.Shared
{
    public class DeliveryModel
    {
        public int OrderId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTimeOffset PreparedAt { get; set; }
    }
}
