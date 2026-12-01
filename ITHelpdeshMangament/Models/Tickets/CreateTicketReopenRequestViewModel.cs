using System.ComponentModel.DataAnnotations;

namespace ITHelpdeshMangament.Models.Tickets;

public class CreateTicketReopenRequestViewModel
{
    [Required(ErrorMessage = "Please enter a reason.")]
    [StringLength(
        1000,
        MinimumLength = 10,
        ErrorMessage = "Reason must be between 10 and 1000 characters.")]
    [Display(Name = "Reason for reopening")]
    public string Reason { get; set; } = string.Empty;

    public Guid TicketId { get; set; }
}
