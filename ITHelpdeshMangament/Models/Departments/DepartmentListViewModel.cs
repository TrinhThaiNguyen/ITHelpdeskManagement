
namespace ITHelpdeshMangament.Models.Departments;

public class DepartmentListViewModel
{
    public List<DepartmentViewModel> Departments { get; set; } = new();

    public string? SearchTerm { get; set; }

    public string? StatusFilter { get; set; }

    public int TotalDepartments => Departments.Count;

    public int ActiveDepartments =>
        Departments.Count(department => department.IsActive);

    public int InactiveDepartments =>
        Departments.Count(department => !department.IsActive);
}
