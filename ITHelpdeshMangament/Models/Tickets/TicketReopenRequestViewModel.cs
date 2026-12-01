namespace ITHelpdeshMangament.Models.Tickets;

public class TicketReopenRequestViewModel
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }

    public string TicketTitle { get; set; } = string.Empty;

    public int TicketStatus { get; set; }

    public Guid RequestedByUserId { get; set; }

    public string RequesterName { get; set; } = string.Empty;

    public string RequesterEmail { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public int Status { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public string? ReviewReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }
}
