using System.ComponentModel.DataAnnotations;

namespace CartFlow.Web.Areas.Admin.ViewModels;

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string Description { get; set; } = string.Empty;

    public int? ParentCategoryId { get; set; }

    public List<CartFlow.Data.Entities.Category> AvailableParents { get; set; } = new();
}
