
using System.ComponentModel.DataAnnotations;

namespace ITHelpdeshMangament.Models.Departments;

public class DepartmentFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Department name is required.")]
    [StringLength(
        100,
        ErrorMessage = "Department name cannot exceed 100 characters.")]
    [Display(Name = "Department Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(
        500,
        ErrorMessage = "Description cannot exceed 500 characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}
