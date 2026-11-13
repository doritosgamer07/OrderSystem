namespace OrderSystem.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string? OrderId { get; set; }
        public int TableNumber { get; set; }
        public int? StationNo { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadyAt { get; set; }

        public OrderType OrderType { get; set; }
        public OrderStatus OrderStatus { get; set; }

        public List<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }


    public enum OrderStatus
    {
        Waiting,Preparing,Ready,Collected,Cancelled
    }

    public enum OrderType
    {
        DineIn,Takeaway
    }
}
