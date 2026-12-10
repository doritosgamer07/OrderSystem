using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderSystem.Algorithms;
using OrderSystem.Data;
using OrderSystem.Models;
using OrderSystem.Services;

namespace OrderSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly KitchenState _state;

        public HomeController(AppDbContext context, KitchenState state)
        {
            _context = context;
            _state = state;
        }

        public IActionResult Index()
        {
            int waitingCount = 0;
            int busyCount = 0;
            int readyCount = 0;

            lock (_state.Lock)
            {
                waitingCount = _state.WaitingOrders.Count;
                readyCount = _state.ReadyOrders.Count;

                for (int i = 0; i < KitchenState.StationCount; i++)
                {
                    if (_state.Stations[i] != null)
                    {
                        busyCount++;
                    }
                }
            }

            ViewBag.WaitingCount = waitingCount;
            ViewBag.BusyCount = busyCount;
            ViewBag.StationCount = KitchenState.StationCount;
            ViewBag.ReadyCount = readyCount;

            return View();
        }

        public IActionResult DailyReport(DateTime? date)
        {
            DateTime selectedDate = DateTime.Today;
            if (date.HasValue)
            {
                selectedDate = date.Value.Date;
            }

            int orderCount = 0;
            int cancelledCount = 0;
            decimal totalRevenue = 0m;

            var itemMap = new Dictionary<string, BestSellerRow>();

            foreach (var order in _context.Orders.Include(o => o.OrderItems))
            {
                if (order.CreatedAt.Date == selectedDate)
                {
                    if (order.OrderStatus == OrderStatus.Cancelled)
                    {
                        cancelledCount++;
                    }
                    else
                    {
                        orderCount++;

                        foreach (var item in order.OrderItems)
                        {
                            decimal lineTotal = item.UnitPrice * item.Quantity;
                            totalRevenue += lineTotal;

                            if (itemMap.ContainsKey(item.MenuItemCode))
                            {
                                itemMap[item.MenuItemCode].Quantity += item.Quantity;
                                itemMap[item.MenuItemCode].Revenue += lineTotal;
                            }
                            else
                            {
                                itemMap[item.MenuItemCode] = new BestSellerRow
                                {
                                    Code = item.MenuItemCode,
                                    Name = item.ItemName,
                                    Quantity = item.Quantity,
                                    Revenue = lineTotal
                                };
                            }
                        }
                    }
                }
            }

            var bestSellers = new List<BestSellerRow>();
            foreach (var row in itemMap.Values)
            {
                bestSellers.Add(row);
            }
            Sorting.SortByQuantityDesc(bestSellers);

            ViewBag.SelectedDate = selectedDate.ToString("yyyy-MM-dd");
            ViewBag.OrderCount = orderCount;
            ViewBag.CancelledCount = cancelledCount;
            ViewBag.TotalRevenue = totalRevenue;

            return View(bestSellers); 
        }

        public IActionResult Benchmark()
        {
            int[] sizes = { 1000, 10000, 100000 };
            int repeats = 1000;
            var results = new List<BenchmarkRow>();

            foreach (int n in sizes)
            {
                var list = new List<MenuItem>();
                for (int i = 1; i <= n; i++)
                {
                    list.Add(new MenuItem
                    {
                        Code = "C" + i.ToString("D6"),
                        Name = "Item " + i,
                        Category = "Test",
                        Price = 1.00m
                    });
                }

                string target = "C" + n.ToString("D6");

                Search.LinearSearch(list, target);
                Search.BinarySearch(list, target);

                var swLinear = Stopwatch.StartNew();
                for (int r = 0; r < repeats; r++)
                {
                    Search.LinearSearch(list, target);
                }
                swLinear.Stop();

                var swBinary = Stopwatch.StartNew();
                for (int r = 0; r < repeats; r++)
                {
                    Search.BinarySearch(list, target);
                }
                swBinary.Stop();

                results.Add(new BenchmarkRow
                {
                    Size = n,
                    Repeats = repeats,
                    LinearMs = swLinear.Elapsed.TotalMilliseconds,
                    BinaryMs = swBinary.Elapsed.TotalMilliseconds
                });
            }

            return View(results);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
