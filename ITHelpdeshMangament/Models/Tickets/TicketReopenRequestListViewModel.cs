namespace ITHelpdeshMangament.Models.Tickets;

public class TicketReopenRequestListViewModel
{
    public List<TicketReopenRequestViewModel> Items { get; set; } = [];

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalCount { get; set; }

    public int TotalPages =>
        (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;

    public string? SearchTerm { get; set; }

    public int? Status { get; set; }

    public string SortBy { get; set; } = "createdAt";

    public bool SortDescending { get; set; } = true;
}
