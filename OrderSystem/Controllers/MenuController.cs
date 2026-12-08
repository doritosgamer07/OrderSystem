using Microsoft.AspNetCore.Mvc;
using OrderSystem.Algorithms;
using OrderSystem.Data;
using OrderSystem.Models;

namespace OrderSystem.Controllers
{
    public class MenuController : Controller
    {
        private readonly AppDbContext _context;

        public MenuController(AppDbContext context)
        {
            _context = context;
        }

        
        private List<MenuItem> LoadSortedMenu()
        {
            List<MenuItem> menu = new List<MenuItem>();
            foreach (MenuItem m in _context.MenuItems)
            {
                menu.Add(m);
            }
            Sorting.SortByCode(menu);
            return menu;
        }

        public IActionResult Index(string? code)
        {
            List<MenuItem> menu = LoadSortedMenu();

            if (Request.Query.ContainsKey("code"))
            {
                if (string.IsNullOrWhiteSpace(code))
                {
                    ViewBag.Error = "Please enter a menu code.";
                }
                else
                {
                    code = code.Trim().ToUpper();
                    int index = Search.BinarySearch(menu, code);

                    if (index == -1)
                    {
                        ViewBag.Error = "Code " + code + " not found.";
                    }
                    else
                    {
                        ViewBag.Found = menu[index];
                        ViewBag.FoundIndex = index;
                    }
                }
            }

            return View(menu);
        }
    }
}