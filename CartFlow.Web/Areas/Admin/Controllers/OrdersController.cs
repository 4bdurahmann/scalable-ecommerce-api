using CartFlow.Data.Data;
using CartFlow.Data.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace CartFlow.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class OrdersController : Controller
{
    private readonly AppDbContext _db;
    public OrdersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? status, string? search, int page = 1, int pageSize = 20)
    {
        var query = _db.Orders.Include(o => o.User).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<Status>(status, true, out var st))
            query = query.Where(o => o.OrderStatus == st);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(o => o.User.Email.Contains(search) || o.Id.ToString() == search);

        var total = await query.CountAsync();
        var orders = await query.OrderByDescending(o => o.OrderDate)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Status = status;
        ViewBag.Search = search;
        ViewBag.Page = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Total = total;
        ViewBag.Statuses = Enum.GetNames(typeof(Status));

        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders
            .Include(o => o.User)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        if (!Enum.TryParse<Status>(status, true, out var newStatus))
        {
            TempData["Error"] = "Invalid status.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var order = await _db.Orders.FindAsync(id);
        if (order == null) return NotFound();

        order.OrderStatus = newStatus;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Order #{id} status updated to {newStatus}.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
