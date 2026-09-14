using CartFlow.Data.Data;
using CartFlow.Web.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace CartFlow.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class DashboardController : Controller
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var totalOrders = await _db.Orders.CountAsync();
        var totalRevenue = totalOrders > 0 ? await _db.Orders.SumAsync(o => o.TotalPrice) : 0m;
        var totalProducts = await _db.Products.CountAsync();
        var totalUsers = await _db.Users.CountAsync();
        var totalCategories = await _db.Categories.CountAsync();

        var lowStockProducts = await _db.Products
            .Include(p => p.Category)
            .Where(p => p.StockQuantity < 10)
            .OrderBy(p => p.StockQuantity)
            .Take(5)
            .ToListAsync();

        var lowStockCount = await _db.Products.CountAsync(p => p.StockQuantity < 10);

        var recentOrders = await _db.Orders
            .Include(o => o.User)
            .OrderByDescending(o => o.OrderDate)
            .Take(5)
            .ToListAsync();

        var ordersByStatus = await _db.Orders
            .GroupBy(o => o.OrderStatus)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync();

        var vm = new DashboardViewModel
        {
            TotalRevenue = totalRevenue,
            TotalOrders = totalOrders,
            TotalProducts = totalProducts,
            TotalUsers = totalUsers,
            TotalCategories = totalCategories,
            LowStockCount = lowStockCount,
            LowStockProducts = lowStockProducts,
            RecentOrders = recentOrders,
            OrdersByStatus = ordersByStatus.ToDictionary(x => x.Status, x => x.Count)
        };

        return View(vm);
    }
}
