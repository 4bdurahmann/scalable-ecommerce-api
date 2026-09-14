using CartFlow.Data.Data;
using CartFlow.Data.Entities;
using CartFlow.Web.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace CartFlow.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class CategoriesController : Controller
{
    private readonly AppDbContext _db;
    public CategoriesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var categories = await _db.Categories
            .Include(c => c.Subcategories)
            .Include(c => c.ParentCategory)
            .Include(c => c.Products)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(categories);
    }

    public async Task<IActionResult> Create()
    {
        var vm = new CategoryFormViewModel
        {
            AvailableParents = await _db.Categories.Where(c => c.ParentCategoryId == null).OrderBy(c => c.Name).ToListAsync()
        };
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.AvailableParents = await _db.Categories.Where(c => c.ParentCategoryId == null).OrderBy(c => c.Name).ToListAsync();
            return View("Form", vm);
        }
        var cat = new Category { Name = vm.Name, Descripion = vm.Description, ParentCategoryId = vm.ParentCategoryId };
        _db.Categories.Add(cat);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Category '{cat.Name}' created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var cat = await _db.Categories.FindAsync(id);
        if (cat == null) return NotFound();
        var vm = new CategoryFormViewModel
        {
            Id = cat.Id,
            Name = cat.Name,
            Description = cat.Descripion,
            ParentCategoryId = cat.ParentCategoryId,
            AvailableParents = await _db.Categories.Where(c => c.ParentCategoryId == null && c.Id != id).OrderBy(c => c.Name).ToListAsync()
        };
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CategoryFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.AvailableParents = await _db.Categories.Where(c => c.ParentCategoryId == null && c.Id != vm.Id).OrderBy(c => c.Name).ToListAsync();
            return View("Form", vm);
        }
        var cat = await _db.Categories.FindAsync(vm.Id);
        if (cat == null) return NotFound();

        if (vm.ParentCategoryId == vm.Id)
        {
            ModelState.AddModelError("ParentCategoryId", "Cannot be parent of itself.");
            vm.AvailableParents = await _db.Categories.Where(c => c.ParentCategoryId == null && c.Id != vm.Id).OrderBy(c => c.Name).ToListAsync();
            return View("Form", vm);
        }

        cat.Name = vm.Name;
        cat.Descripion = vm.Description;
        cat.ParentCategoryId = vm.ParentCategoryId;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Category '{cat.Name}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var cat = await _db.Categories
            .Include(c => c.Products)
            .Include(c => c.Subcategories)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (cat == null) return NotFound();

        if (cat.Products.Any())
        {
            TempData["Error"] = "Cannot delete category with products.";
            return RedirectToAction(nameof(Index));
        }
        if (cat.Subcategories.Any())
        {
            TempData["Error"] = "Cannot delete category with subcategories. Remove subcategories first.";
            return RedirectToAction(nameof(Index));
        }

        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category deleted.";
        return RedirectToAction(nameof(Index));
    }
}
