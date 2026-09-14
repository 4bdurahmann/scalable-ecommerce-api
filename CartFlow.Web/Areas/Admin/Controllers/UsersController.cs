using CartFlow.Data.Data;
using CartFlow.Data.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CartFlow.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class UsersController : Controller
{
    private readonly AppDbContext _db;
    public UsersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search, string? role, int page = 1, int pageSize = 20)
    {
        var query = _db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.Email.Contains(search) || u.FirstName.Contains(search) || u.LastName.Contains(search));
        if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<Role>(role, true, out var r))
            query = query.Where(u => u.UserRole == r);

        var total = await query.CountAsync();
        var users = await query.OrderByDescending(u => u.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Search = search;
        ViewBag.Role = role;
        ViewBag.Page = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Total = total;
        ViewBag.Roles = Enum.GetNames(typeof(Role));

        return View(users);
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await _db.Users.Include(u => u.Addresses).FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();
        var orders = await _db.Orders.Where(o => o.UserId == id).OrderByDescending(o => o.OrderDate).Take(10).ToListAsync();
        ViewBag.Orders = orders;
        return View(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleRole(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (user.Id == currentUserId)
        {
            TempData["Error"] = "Cannot change your own role.";
            return RedirectToAction(nameof(Index));
        }

        user.UserRole = user.UserRole == Role.ADMIN ? Role.CUSTOMER : Role.ADMIN;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"User {user.Email} role changed to {user.UserRole}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (user.Id == currentUserId)
        {
            TempData["Error"] = "Cannot delete yourself.";
            return RedirectToAction(nameof(Index));
        }

        // restrict delete handled via cascade; just remove
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        TempData["Success"] = "User deleted.";
        return RedirectToAction(nameof(Index));
    }
}
