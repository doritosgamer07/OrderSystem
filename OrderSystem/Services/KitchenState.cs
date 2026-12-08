using Microsoft.EntityFrameworkCore;
using OrderSystem.Data;
using OrderSystem.Models;

namespace OrderSystem.Services
{
    public class KitchenState
    {
        public const int StationCount = 3;

        public object Lock = new object();

        public Queue<Order> WaitingOrders = new Queue<Order>();
        public Queue<Order> ReadyOrders = new Queue<Order>();
        public Order?[] Stations = new Order?[StationCount];

        public Dictionary<string, Order> OrdersByNumber = new Dictionary<string, Order>();
        public Dictionary<int, Stack<MenuItem>> Carts = new Dictionary<int, Stack<MenuItem>>();

        public int NextOrderNumber = 1;

        public void LoadFromDatabase(AppDbContext db)
        {
            foreach (Order order in db.Orders.Include(o => o.OrderItems))
            {
                if (!string.IsNullOrEmpty(order.OrderId))
                {
                    OrdersByNumber[order.OrderId] = order;

                    int num = int.Parse(order.OrderId.Substring(4));
                    if (num >= NextOrderNumber)
                    {
                        NextOrderNumber = num + 1;
                    }
                }

                if (order.OrderStatus == OrderStatus.Waiting)
                {
                    WaitingOrders.Enqueue(order);
                }
                else if (order.OrderStatus == OrderStatus.Preparing && order.StationNo != null)
                {
                    Stations[order.StationNo.Value - 1] = order;
                }
                else if (order.OrderStatus == OrderStatus.Ready)
                {
                    ReadyOrders.Enqueue(order);
                }
            }
        }
    }
}
