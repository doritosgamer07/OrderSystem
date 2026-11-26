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
            lock (Lock)
            {
                WaitingOrders.Clear();
                ReadyOrders.Clear();
                OrdersByNumber.Clear();
                Stations = new Order?[StationCount];
                NextOrderNumber = 1;

                foreach (Order order in db.Orders.Include(o => o.OrderItems))
                {
                    if (!string.IsNullOrEmpty(order.OrderId))
                    {
                        OrdersByNumber[order.OrderId] = order;
                        UpdateNextOrderNumber(order.OrderId);
                    }

                    if (order.OrderStatus == OrderStatus.Waiting)
                    {
                        WaitingOrders.Enqueue(order);
                    }
                    else if (order.OrderStatus == OrderStatus.Preparing && order.StationNo.HasValue)
                    {
                        int slot = order.StationNo.Value - 1;
                        if (slot >= 0 && slot < StationCount)
                        {
                            Stations[slot] = order;
                        }
                    }
                    else if (order.OrderStatus == OrderStatus.Ready)
                    {
                        ReadyOrders.Enqueue(order);
                    }
                }
            }
        }

        private void UpdateNextOrderNumber(string orderId)
        {
            if (orderId.Length <= 4)
            {
                return;
            }

            if (int.TryParse(orderId.Substring(4), out int number) && number >= NextOrderNumber)
            {
                NextOrderNumber = number + 1;
            }
        }
    }
}
