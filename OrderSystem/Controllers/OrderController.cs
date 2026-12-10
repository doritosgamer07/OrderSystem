using Microsoft.AspNetCore.Mvc;
using OrderSystem.Algorithms;
using OrderSystem.Data;
using OrderSystem.Models;
using OrderSystem.Services;

namespace OrderSystem.Controllers
{
    public class OrderController : Controller
    {
        private readonly AppDbContext _context;
        private readonly KitchenState _state;

        public OrderController(AppDbContext context, KitchenState state)
        {
            _context = context;
            _state = state;
        }

        private List<MenuItem> LoadSortedMenu()
        {
            var menu = new List<MenuItem>();
            foreach (var item in _context.MenuItems)
            {
                menu.Add(item);
            }
            Sorting.SortByCode(menu);
            return menu;
        }

        private Stack<MenuItem> GetCart(int tableNo)
        {
            if (!_state.Carts.ContainsKey(tableNo))
            {
                _state.Carts[tableNo] = new Stack<MenuItem>();
            }
            return _state.Carts[tableNo];
        }

        private int GetQueuePosition(string orderNo)
        {
            int pos = 1;
            foreach (var o in _state.WaitingOrders)
            {
                if (o.OrderId == orderNo)
                {
                    return pos;
                }
                pos++;
            }
            return 0;
        }

        public IActionResult New(string? tableNo)
        {
            int selectedTable = 1;

            if (Request.Query.ContainsKey("tableNo"))
            {
                if (string.IsNullOrWhiteSpace(tableNo) || !int.TryParse(tableNo.Trim(), out int parsed) || parsed < 1 || parsed > 20)
                {
                    ViewBag.Error = "Invalid table number. Please choose a table from 1 to 20.";
                }
                else
                {
                    selectedTable = parsed;
                }
            }

            var menu = LoadSortedMenu();
            var cartItems = new List<MenuItem>();
            decimal total = 0m;

            lock (_state.Lock)
            {
                if (_state.Carts.ContainsKey(selectedTable))
                {
                    foreach (var item in _state.Carts[selectedTable])
                    {
                        cartItems.Add(item);
                        total += item.Price;
                    }
                }
            }

            ViewBag.TableNo = selectedTable;
            ViewBag.CartItems = cartItems;
            ViewBag.Total = total;

            return View(menu);
        }

        [HttpPost]
        public IActionResult AddByCode(int tableNo, string? code)
        {
            if (tableNo < 1 || tableNo > 20)
            {
                TempData["Error"] = "Invalid table number. Please choose a table from 1 to 20.";
                return RedirectToAction("New", new { tableNo = 1 });
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                TempData["Error"] = "Please enter a menu code.";
                return RedirectToAction("New", new { tableNo });
            }

            string cleanCode = code.Trim().ToUpper();
            var menu = LoadSortedMenu();
            int index = Search.BinarySearch(menu, cleanCode);

            if (index == -1)
            {
                TempData["Error"] = "Code " + cleanCode + " not found.";
                return RedirectToAction("New", new { tableNo });
            }

            var found = menu[index];

            lock (_state.Lock)
            {
                var cart = GetCart(tableNo);
                cart.Push(found);
            }

            return RedirectToAction("New", new { tableNo });
        }

        [HttpPost]
        public IActionResult Undo(int tableNo)
        {
            if (tableNo < 1 || tableNo > 20)
            {
                TempData["Error"] = "Invalid table number. Please choose a table from 1 to 20.";
                return RedirectToAction("New", new { tableNo = 1 });
            }

            lock (_state.Lock)
            {
                var cart = GetCart(tableNo);
                if (cart.Count == 0)
                {
                    TempData["Error"] = "Cart is empty. Nothing to undo.";
                }
                else
                {
                    cart.Pop();
                }
            }

            return RedirectToAction("New", new { tableNo });
        }

        [HttpPost]
        public IActionResult Clear(int tableNo)
        {
            if (tableNo < 1 || tableNo > 20)
            {
                TempData["Error"] = "Invalid table number. Please choose a table from 1 to 20.";
                return RedirectToAction("New", new { tableNo = 1 });
            }

            lock (_state.Lock)
            {
                if (_state.Carts.ContainsKey(tableNo))
                {
                    _state.Carts[tableNo].Clear();
                }
            }

            return RedirectToAction("New", new { tableNo });
        }

        [HttpPost]
        public IActionResult SendToKitchen(int tableNo, OrderType orderType)
        {
            if (tableNo < 1 || tableNo > 20)
            {
                TempData["Error"] = "Invalid table number. Please choose a table from 1 to 20.";
                return RedirectToAction("New", new { tableNo = 1 });
            }

            string orderNo = "";
            int position = 0;

            lock (_state.Lock)
            {
                var cart = GetCart(tableNo);
                if (cart.Count == 0)
                {
                    TempData["Error"] = "Cart is empty. Add items before sending to kitchen.";
                    return RedirectToAction("New", new { tableNo });
                }

                orderNo = "EDV-" + _state.NextOrderNumber.ToString("D4");
                _state.NextOrderNumber++;

                var order = new Order
                {
                    OrderId = orderNo,
                    TableNumber = tableNo,
                    OrderType = orderType,
                    OrderStatus = OrderStatus.Waiting,
                    CreatedAt = DateTime.Now
                };

                var grouped = new Dictionary<string, OrderItem>();
                foreach (var item in cart)
                {
                    if (grouped.ContainsKey(item.Code))
                    {
                        grouped[item.Code].Quantity++;
                    }
                    else
                    {
                        grouped[item.Code] = new OrderItem
                        {
                            MenuItemCode = item.Code,
                            ItemName = item.Name,
                            UnitPrice = item.Price,
                            Quantity = 1
                        };
                    }
                }

                foreach (var line in grouped.Values)
                {
                    order.OrderItems.Add(line);
                }

                _context.Orders.Add(order);
                _context.SaveChanges();

                _state.OrdersByNumber[orderNo] = order;
                _state.WaitingOrders.Enqueue(order);
                cart.Clear();

                position = GetQueuePosition(orderNo);
            }

            TempData["Message"] = "Order " + orderNo + " placed. Position in queue: " + position + ".";
            return RedirectToAction("Status", new { orderNo });
        }

        [HttpGet]
        public IActionResult Status(string? orderNo)
        {
            Order? found = null;
            decimal total = 0m;
            int? position = null;

            if (Request.Query.ContainsKey("orderNo"))
            {
                if (string.IsNullOrWhiteSpace(orderNo))
                {
                    ViewBag.Error = "Please enter an order number.";
                }
                else
                {
                    string clean = orderNo.Trim().ToUpper();
                    ViewBag.SearchOrderNo = clean;

                    lock (_state.Lock)
                    {
                        if (_state.OrdersByNumber.ContainsKey(clean))
                        {
                            var order = _state.OrdersByNumber[clean];
                            found = order;

                            foreach (var item in order.OrderItems)
                            {
                                total += item.UnitPrice * item.Quantity;
                            }

                            if (order.OrderStatus == OrderStatus.Waiting)
                            {
                                int pos = GetQueuePosition(clean);
                                if (pos > 0)
                                {
                                    position = pos;
                                }
                            }
                        }
                        else
                        {
                            ViewBag.Error = "Order " + clean + " not found.";
                        }
                    }
                }
            }

            ViewBag.Total = total;
            ViewBag.Position = position;
            return View(found);
        }

        [HttpGet]
        public IActionResult Kitchen()
        {
            var waiting = new List<Order>();
            var stations = new List<Order?>();
            var ready = new List<Order>();

            lock (_state.Lock)
            {
                foreach (var o in _state.WaitingOrders)
                {
                    waiting.Add(o);
                }

                for (int i = 0; i < KitchenState.StationCount; i++)
                {
                    stations.Add(_state.Stations[i]);
                }

                foreach (var o in _state.ReadyOrders)
                {
                    ready.Add(o);
                }
            }

            ViewBag.Waiting = waiting;
            ViewBag.Stations = stations;
            ViewBag.Ready = ready;
            ViewBag.StationCount = KitchenState.StationCount;

            return View();
        }

        [HttpPost]
        public IActionResult StartNext()
        {
            lock (_state.Lock)
            {
                if (_state.WaitingOrders.Count == 0)
                {
                    TempData["Error"] = "No orders waiting.";
                    return RedirectToAction("Kitchen");
                }

                int freeSlot = -1;
                for (int i = 0; i < KitchenState.StationCount; i++)
                {
                    if (_state.Stations[i] == null)
                    {
                        freeSlot = i;
                        break;
                    }
                }

                if (freeSlot == -1)
                {
                    TempData["Error"] = "All " + KitchenState.StationCount + " stations busy. " + _state.WaitingOrders.Count + " orders waiting.";
                    return RedirectToAction("Kitchen");
                }

                var order = _state.WaitingOrders.Dequeue();
                order.OrderStatus = OrderStatus.Preparing;
                order.StationNo = freeSlot + 1;
                _state.Stations[freeSlot] = order;

                _context.Orders.Update(order);
                _context.SaveChanges();

                TempData["Message"] = "Order " + order.OrderId + " started at Station " + order.StationNo + ".";
            }

            return RedirectToAction("Kitchen");
        }

        [HttpPost]
        public IActionResult StationDone(int stationIndex)
        {
            if (stationIndex < 0 || stationIndex >= KitchenState.StationCount)
            {
                TempData["Error"] = "Invalid station.";
                return RedirectToAction("Kitchen");
            }

            lock (_state.Lock)
            {
                var order = _state.Stations[stationIndex];
                if (order == null)
                {
                    TempData["Error"] = "Station " + (stationIndex + 1) + " is already free.";
                    return RedirectToAction("Kitchen");
                }

                _state.Stations[stationIndex] = null;
                order.OrderStatus = OrderStatus.Ready;
                order.StationNo = null;
                order.ReadyAt = DateTime.Now;
                _state.ReadyOrders.Enqueue(order);

                _context.Orders.Update(order);
                _context.SaveChanges();

                TempData["Message"] = "Order " + order.OrderId + " is now Ready.";
            }

            return RedirectToAction("Kitchen");
        }

        [HttpPost]
        public IActionResult CallNext()
        {
            lock (_state.Lock)
            {
                if (_state.ReadyOrders.Count == 0)
                {
                    TempData["Error"] = "No ready orders to call.";
                    return RedirectToAction("Kitchen");
                }

                var order = _state.ReadyOrders.Dequeue();
                order.OrderStatus = OrderStatus.Collected;

                _context.Orders.Update(order);
                _context.SaveChanges();

                TempData["Message"] = "Order " + order.OrderId + " collected.";
            }

            return RedirectToAction("Kitchen");
        }

        [HttpPost]
        public IActionResult Cancel(string? orderNo)
        {
            if (string.IsNullOrWhiteSpace(orderNo))
            {
                TempData["Error"] = "Please enter an order number.";
                return RedirectToAction("Status");
            }

            string clean = orderNo.Trim().ToUpper();

            lock (_state.Lock)
            {
                if (!_state.OrdersByNumber.ContainsKey(clean))
                {
                    TempData["Error"] = "Order " + clean + " not found.";
                    return RedirectToAction("Status", new { orderNo = clean });
                }

                var order = _state.OrdersByNumber[clean];
                if (order.OrderStatus != OrderStatus.Waiting)
                {
                    TempData["Error"] = "Only Waiting orders can be cancelled.";
                    return RedirectToAction("Status", new { orderNo = clean });
                }

                var temp = new Queue<Order>();
                while (_state.WaitingOrders.Count > 0)
                {
                    var current = _state.WaitingOrders.Dequeue();
                    if (current.OrderId != clean)
                    {
                        temp.Enqueue(current);
                    }
                }
                while (temp.Count > 0)
                {
                    _state.WaitingOrders.Enqueue(temp.Dequeue());
                }

                order.OrderStatus = OrderStatus.Cancelled;
                _context.Orders.Update(orderorder);
                _context.SaveChanges();

                TempData["Message"] = "Order " + clean + " has been cancelled.";
            }

            return RedirectToAction("Status", new { orderNo = clean });
        }
    }
}
