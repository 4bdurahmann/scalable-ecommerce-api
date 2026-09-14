using CartFlow.Data.Data;
using CartFlow.Data.Entities;
using CartFlow.Web.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace CartFlow.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class ProductsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ProductsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<IActionResult> Index(string? search, int? categoryId, int page = 1, int pageSize = 20)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.ProductImages)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Description.Contains(search));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var total = await query.CountAsync();
        var products = await query.OrderByDescending(p => p.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();

        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = categories;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);

        return View(products);
    }

    public async Task<IActionResult> Create()
    {
        var vm = new ProductFormViewModel
        {
            AvailableCategories = await _db.Categories.OrderBy(c => c.Name).ToListAsync()
        };
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.AvailableCategories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            return View("Form", vm);
        }

        var product = new Product
        {
            Name = vm.Name,
            Description = vm.Description,
            UnitPrice = vm.UnitPrice,
            StockQuantity = vm.StockQuantity,
            CategoryId = vm.CategoryId
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        await SaveImagesAsync(product.Id, vm.Images);

        TempData["Success"] = $"Product '{product.Name}' created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products.Include(p => p.ProductImages).FirstOrDefaultAsync(p => p.Id == id);
        if (product == null) return NotFound();

        var vm = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            UnitPrice = product.UnitPrice,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            ExistingImages = product.ProductImages.ToList(),
            AvailableCategories = await _db.Categories.OrderBy(c => c.Name).ToListAsync()
        };
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProductFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.AvailableCategories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            vm.ExistingImages = await _db.ProductImages.Where(pi => pi.ProductId == vm.Id).ToListAsync();
            return View("Form", vm);
        }

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == vm.Id);
        if (product == null) return NotFound();

        product.Name = vm.Name;
        product.Description = vm.Description;
        product.UnitPrice = vm.UnitPrice;
        product.StockQuantity = vm.StockQuantity;
        product.CategoryId = vm.CategoryId;
        await _db.SaveChangesAsync();

        await SaveImagesAsync(product.Id, vm.Images);

        TempData["Success"] = $"Product '{product.Name}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products
            .Include(p => p.OrderItems)
            .Include(p => p.CartItems)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (product == null) return NotFound();

        if (product.OrderItems.Any() || product.CartItems.Any())
        {
            TempData["Error"] = "Cannot delete product with existing orders or cart items.";
            return RedirectToAction(nameof(Index));
        }

        // remove images from disk
        var images = await _db.ProductImages.Where(pi => pi.ProductId == id).ToListAsync();
        var folder = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "images", "products", id.ToString());
        try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch { }

        _db.ProductImages.RemoveRange(images);
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Product deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(int id, int productId)
    {
        var img = await _db.ProductImages.FirstOrDefaultAsync(pi => pi.Id == id);
        if (img == null) return NotFound();

        var filePath = Path.Combine(_env.WebRootPath ?? "", img.Image.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        try { if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath); } catch { }

        _db.ProductImages.Remove(img);
        await _db.SaveChangesAsync();

        // ensure at least one primary
        var remaining = await _db.ProductImages.Where(pi => pi.ProductId == productId).ToListAsync();
        if (remaining.Any() && !remaining.Any(r => r.IsPrimary))
        {
            remaining.First().IsPrimary = true;
            await _db.SaveChangesAsync();
        }

        TempData["Success"] = "Image removed.";
        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    private async Task SaveImagesAsync(int productId, List<IFormFile>? files)
    {
        if (files == null || !files.Any()) return;

        var root = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var folder = Path.Combine(root, "images", "products", productId.ToString());
        Directory.CreateDirectory(folder);

        var existingCount = await _db.ProductImages.CountAsync(pi => pi.ProductId == productId);

        foreach (var file in files)
        {
            if (file.Length == 0) continue;
            var ext = Path.GetExtension(file.FileName);
            if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".avif" }.Contains(ext.ToLower())) continue;

            var fileName = $"{Guid.NewGuid():N}{ext}";
            var path = Path.Combine(folder, fileName);
            using (var stream = new FileStream(path, FileMode.Create))
                await file.CopyToAsync(stream);

            var isPrimary = existingCount == 0;
            _db.ProductImages.Add(new ProductImage
            {
                ProductId = productId,
                Image = $"/images/products/{productId}/{fileName}",
                IsPrimary = isPrimary
            });
            existingCount++;
        }
        await _db.SaveChangesAsync();
    }
}
