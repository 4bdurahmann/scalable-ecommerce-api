using CartFlow.Data.Entities;

namespace CartFlow.Web.Areas.Admin.ViewModels;

public class DashboardViewModel
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int TotalProducts { get; set; }
    public int TotalUsers { get; set; }
    public int TotalCategories { get; set; }
    public int LowStockCount { get; set; }
    public List<Product> LowStockProducts { get; set; } = new();
    public List<Order> RecentOrders { get; set; } = new();
    public Dictionary<string, int> OrdersByStatus { get; set; } = new();
    public List<Product> TopProducts { get; set; } = new();
}
