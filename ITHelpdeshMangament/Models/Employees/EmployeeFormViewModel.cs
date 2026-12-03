using System.ComponentModel.DataAnnotations;
using ITHelpdeshMangament.Models.Departments;

namespace ITHelpdeshMangament.Models.Employees;

public class EmployeeFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(150, ErrorMessage = "Full name cannot exceed 150 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email address.")]
    [StringLength(256)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Please select a department.")]
    [Display(Name = "Department")]
    public Guid DepartmentId { get; set; }

    public List<DepartmentViewModel> Departments { get; set; } = new();
}
