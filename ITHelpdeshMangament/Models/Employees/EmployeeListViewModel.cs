namespace ITHelpdeshMangament.Models.Employees;

public class EmployeeListViewModel
{
    public List<EmployeeViewModel> Employees { get; set; } = new();

    public string? SearchTerm { get; set; }

    public string? StatusFilter { get; set; }

    public int TotalEmployees => Employees.Count;

    public int ActiveEmployees => Employees.Count(e => e.IsActive);

    public int InactiveEmployees => Employees.Count(e => !e.IsActive);
}
