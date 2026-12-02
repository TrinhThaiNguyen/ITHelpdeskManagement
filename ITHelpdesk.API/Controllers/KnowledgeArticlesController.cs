
using System.Security.Claims;
using ITHelpdesk.Application.DTOs.KnowledgeBase;
using ITHelpdesk.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpdesk.API.Controllers;

[ApiController]
[Route("api/knowledge-articles")]
[Authorize]
public class KnowledgeArticlesController : ControllerBase
{
    private readonly IKnowledgeArticleService _articleService;

    public KnowledgeArticlesController(
        IKnowledgeArticleService articleService)
    {
        _articleService = articleService;
    }

    // GET: api/knowledge-articles
    [HttpGet]
    [Authorize(Roles = "Admin,ITStaff,Requester")]
    public async Task<IActionResult> GetPaged(
        [FromQuery] string? keyword,
        [FromQuery] Guid? categoryId,
        [FromQuery] int? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var publishedOnly =
            User.IsInRole("ITStaff") ||
            User.IsInRole("Requester");

        var result = await _articleService.GetPagedAsync(
            keyword,
            categoryId,
            status,
            pageNumber,
            pageSize,
            publishedOnly,
            cancellationToken: cancellationToken);

        return Ok(result);
    }

    // GET: api/knowledge-articles/analytics
    [HttpGet("analytics")]
    [Authorize(Roles = "Admin,ITStaff")]
    public async Task<IActionResult> GetAnalytics(
        CancellationToken cancellationToken = default)
    {
        var result = await _articleService.GetAnalyticsAsync(
            cancellationToken);

        return Ok(result);
    }

    // GET: api/knowledge-articles/related
    [HttpGet("related")]
    [Authorize(Roles = "Admin,ITStaff,Requester")]
    public async Task<IActionResult> GetRelatedPublished(
        [FromQuery] string keyword,
        [FromQuery] int take = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return Ok(Array.Empty<KnowledgeArticleResponse>());

        var result = await _articleService.GetRelatedPublishedAsync(
            keyword,
            take,
            cancellationToken);

        return Ok(result);
    }

    // GET: api/knowledge-articles/mine
    [HttpGet("mine")]
    [Authorize(Roles = "ITStaff")]
    public async Task<IActionResult> GetMyArticles(
        [FromQuery] string? keyword,
        [FromQuery] Guid? categoryId,
        [FromQuery] int? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var employeeIdClaim = User.FindFirst("employee_id")?.Value;

        if (!Guid.TryParse(employeeIdClaim, out var employeeId))
        {
            return Forbid();
        }

        var result = await _articleService.GetPagedAsync(
            keyword,
            categoryId,
            status,
            pageNumber,
            pageSize,
            publishedOnly: false,
            authorId: employeeId,
            cancellationToken: cancellationToken);

        return Ok(result);
    }

    // GET: api/knowledge-articles/{id}
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,ITStaff,Requester")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var publishedOnly = User.IsInRole("Requester");

        var article = await _articleService.GetByIdAsync(
            id,
            publishedOnly,
            cancellationToken);

        if (article == null)
        {
            return NotFound(new
            {
                message = "Knowledge article not found."
            });
        }

        return Ok(article);
    }

    // POST: api/knowledge-articles
    [HttpPost]
    [Authorize(Roles = "Admin,ITStaff")]
    public async Task<IActionResult> Create(
        [FromBody] CreateKnowledgeArticleRequest request,
        CancellationToken cancellationToken)
    {
        var employeeIdClaim = User.FindFirst("employee_id")?.Value;

        if (!Guid.TryParse(employeeIdClaim, out var employeeId))
        {
            return BadRequest(new
            {
                message = "Your account must be linked to an employee before creating an article."
            });
        }

        try
        {
            var articleId = await _articleService.CreateAsync(
                request,
                employeeId,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = articleId },
                new { id = articleId });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PUT: api/knowledge-articles/{id}
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,ITStaff")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateKnowledgeArticleRequest request,
        CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole("Admin");
        var employeeIdClaim = User.FindFirst("employee_id")?.Value;

        var employeeId = Guid.Empty;

        if (!isAdmin &&
            !Guid.TryParse(employeeIdClaim, out employeeId))
        {
            return Forbid();
        }

        try
        {
            var updated = await _articleService.UpdateAsync(
                id,
                request,
                employeeId,
                isAdmin,
                cancellationToken);

            if (!updated)
            {
                return NotFound(new
                {
                    message = "Knowledge article not found."
                });
            }

            return Ok(new
            {
                message = "Knowledge article updated successfully."
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PATCH: api/knowledge-articles/{id}/status
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Admin,ITStaff")]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeKnowledgeArticleStatusRequest request,
        CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole("Admin");
        var employeeIdClaim = User.FindFirst("employee_id")?.Value;

        var employeeId = Guid.Empty;

        if (!isAdmin &&
            !Guid.TryParse(employeeIdClaim, out employeeId))
        {
            return Forbid();
        }

        try
        {
            var updated = await _articleService.ChangeStatusAsync(
                id,
                (int)request.Status,
                employeeId,
                isAdmin,
                cancellationToken);

            if (!updated)
            {
                return NotFound(new
                {
                    message = "Knowledge article not found."
                });
            }

            return Ok(new
            {
                message = "Knowledge article status updated successfully."
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST: api/knowledge-articles/{id}/feedback
    [HttpPost("{id:guid}/feedback")]
    [Authorize(Roles = "Admin,ITStaff,Requester")]
    public async Task<IActionResult> SubmitFeedback(
        Guid id,
        [FromBody] SubmitKnowledgeArticleFeedbackRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var submitted = await _articleService.SubmitFeedbackAsync(
            id,
            userId,
            request.IsHelpful,
            cancellationToken);

        if (!submitted)
        {
            return BadRequest(new
            {
                message = "Feedback can only be submitted for published articles."
            });
        }

        return Ok(new
        {
            message = "Feedback submitted successfully."
        });
    }
}
