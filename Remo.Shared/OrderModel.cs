using System.ComponentModel.DataAnnotations;

namespace Remo.Shared
{
    public class OrderModel
    {
        [Required]
        public int Id { get; set; }
        [Required]
        public string Title { get; set; }
        public decimal Price { get; set; }
        


    }
}
