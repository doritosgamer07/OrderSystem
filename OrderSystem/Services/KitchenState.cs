using Microsoft.EntityFrameworkCore;
using OrderSystem.Data;
using OrderSystem.Models;

namespace OrderSystem.Services
{
    public class KitchenState
    {
        public Queue<Order> WaitingOrders { get; set; } = new Queue<Order>();
        public List<Order> PreparingOrders { get; set; } = new List<Order>();
        public List<Order> ReadyOrders { get; set; } = new List<Order>();

        public int NextOrderNumber { get; set; } = 1;

        public void LoadFromDatabase(AppDbContext db)
        {
            WaitingOrders.Clear();
            PreparingOrders.Clear();
            ReadyOrders.Clear();
            NextOrderNumber = 1;

            foreach (Order order in db.Orders.Include(o => o.OrderItems))
            {
                if (!string.IsNullOrEmpty(order.OrderId))
                {
                    int number = int.Parse(order.OrderId);
                    if (number >= NextOrderNumber)
                    {
                        NextOrderNumber = number + 1;
                    }
                }

                if (order.OrderStatus == OrderStatus.Waiting)
                {
                    WaitingOrders.Enqueue(order);
                }
                else if (order.OrderStatus == OrderStatus.Preparing)
                {
                    PreparingOrders.Add(order);
                }
                else if (order.OrderStatus == OrderStatus.Ready)
                {
                    ReadyOrders.Add(order);
                }
            }
        }
    }
}
