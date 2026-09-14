using System.ComponentModel.DataAnnotations;
using CartFlow.Data.Entities;

namespace CartFlow.Web.Areas.Admin.ViewModels;

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required, Range(0.01, 999999)]
    public decimal UnitPrice { get; set; }

    [Required, Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Required]
    public int CategoryId { get; set; }

    public List<IFormFile>? Images { get; set; }

    public List<Category> AvailableCategories { get; set; } = new();
    public List<ProductImage> ExistingImages { get; set; } = new();
}
