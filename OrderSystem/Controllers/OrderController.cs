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
            List<MenuItem> menu = new List<MenuItem>();
            foreach (MenuItem item in _context.MenuItems)
            {
                menu.Add(item);
            }
            Sorting.SortByCode(menu);
            return menu;
        }

        private bool IsValidTable(int tableNo)
        {
            return tableNo >= 1 && tableNo <= 20;
        }

        private Stack<MenuItem> GetOrCreateCart(int tableNo)
        {
            if (!_state.Carts.ContainsKey(tableNo))
            {
                _state.Carts[tableNo] = new Stack<MenuItem>();
            }
            return _state.Carts[tableNo];
        }

        public IActionResult New(string? tableNo)
        {
            int selectedTable = 1;

            if (tableNo != null)
            {
                if (!int.TryParse(tableNo.Trim(), out int parsed) || !IsValidTable(parsed))
                {
                    ViewBag.Error = "Invalid table number. Please choose a table from 1 to 20.";
                }
                else
                {
                    selectedTable = parsed;
                }
            }

            List<MenuItem> menu = LoadSortedMenu();
            List<MenuItem> cartItems = new List<MenuItem>();
            decimal total = 0m;

            lock (_state.Lock)
            {
                if (_state.Carts.ContainsKey(selectedTable))
                {
                    foreach (MenuItem item in _state.Carts[selectedTable])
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
            if (!IsValidTable(tableNo))
            {
                TempData["Error"] = "Invalid table number. Please choose a table from 1 to 20.";
                return RedirectToAction("New", new { tableNo = 1 });
            }

            string cleanCode = (code ?? "").Trim().ToUpper();
            if (cleanCode == "")
            {
                TempData["Error"] = "Please enter a menu code.";
                return RedirectToAction("New", new { tableNo = tableNo });
            }

            List<MenuItem> menu = LoadSortedMenu();
            int index = Search.BinarySearch(menu, cleanCode);

            if (index == -1)
            {
                TempData["Error"] = "Code " + cleanCode + " not found.";
                return RedirectToAction("New", new { tableNo = tableNo });
            }

            MenuItem found = menu[index];

            lock (_state.Lock)
            {
                Stack<MenuItem> cart = GetOrCreateCart(tableNo);
                cart.Push(found);
            }

            return RedirectToAction("New", new { tableNo = tableNo });
        }

        [HttpPost]
        public IActionResult Undo(int tableNo)
        {
            if (!IsValidTable(tableNo))
            {
                TempData["Error"] = "Invalid table number. Please choose a table from 1 to 20.";
                return RedirectToAction("New", new { tableNo = 1 });
            }

            lock (_state.Lock)
            {
                Stack<MenuItem> cart = GetOrCreateCart(tableNo);
                if (cart.Count == 0)
                {
                    TempData["Error"] = "Cart is empty. Nothing to undo.";
                }
                else
                {
                    cart.Pop();
                }
            }

            return RedirectToAction("New", new { tableNo = tableNo });
        }

        [HttpPost]
        public IActionResult Clear(int tableNo)
        {
            if (!IsValidTable(tableNo))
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

            return RedirectToAction("New", new { tableNo = tableNo });
        }
    }
}
