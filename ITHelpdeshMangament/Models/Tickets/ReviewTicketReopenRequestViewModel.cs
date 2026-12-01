
using System.ComponentModel.DataAnnotations;

namespace ITHelpdeshMangament.Models.Tickets;

public class ReviewTicketReopenRequestViewModel
{
    public Guid RequestId { get; set; }

    [Required(ErrorMessage = "Please select Approve or Reject.")]
    [Display(Name = "Decision")]
    public bool? IsApproved { get; set; }

    [StringLength(
        1000,
        ErrorMessage = "Review reason cannot exceed 1000 characters.")]
    [Display(Name = "Review reason")]
    public string? ReviewReason { get; set; }
}
