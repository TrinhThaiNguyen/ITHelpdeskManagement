
using ITHelpdeshMangament.Models.Tickets;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Net;
using System.Net.Http.Headers;
using ITHelpdeshMangament.Models.Common;
using System.Net.Http.Json;
using System.Text.Json;

namespace ITHelpdeshMangament.Services.Tickets;

public class TicketApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public TicketApiService(
        HttpClient httpClient,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<TicketListViewModel> GetTicketsAsync(
        TicketListViewModel filters,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"pageNumber={filters.PageNumber}",
            $"pageSize={filters.PageSize}",
            "sortBy=createdAt",
            "sortDescending=true"
        };

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            query.Add(
                $"searchTerm={Uri.EscapeDataString(filters.SearchTerm)}");
        }

        if (filters.Status.HasValue)
        {
            query.Add($"status={filters.Status.Value}");
        }

        if (filters.Priority.HasValue)
        {
            query.Add($"priority={filters.Priority.Value}");
        }

        if (filters.DepartmentId.HasValue)
        {
            query.Add($"departmentId={filters.DepartmentId.Value}");
        }

        if (filters.AssigneeId.HasValue)
        {
            query.Add($"assigneeId={filters.AssigneeId.Value}");
        }

        var url = $"api/tickets?{string.Join("&", query)}";

        var result = await GetAsync<PagedTicketResponse>(
            url,
            cancellationToken);

        return new TicketListViewModel
        {
            Items = result?.Items.Select(ticket => new TicketItemViewModel
            {
                Id = ticket.Id,
                Title = ticket.Title,
                Description = ticket.Description,
                Status = ticket.Status,
                Priority = ticket.Priority,
                CategoryName = ticket.CategoryName,
                DepartmentName = ticket.DepartmentName,
                RequesterId = ticket.RequesterId,
                AssigneeId = ticket.AssigneeId,
                CreatedAt = ticket.CreatedAt,
                UpdatedAt = ticket.UpdatedAt
            }).ToList() ?? [],

            PageNumber = result?.PageNumber ?? filters.PageNumber,
            PageSize = result?.PageSize ?? filters.PageSize,
            TotalCount = result?.TotalCount ?? 0,
            SearchTerm = filters.SearchTerm,
            Status = filters.Status,
            Priority = filters.Priority,
            DepartmentId = filters.DepartmentId,
            AssigneeId = filters.AssigneeId
        };
    }


    public async Task<TicketDetailsViewModel?> GetTicketByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Ticket ID cannot be empty.",
                nameof(id));
        }

        var result = await GetAsync<TicketDetailsViewModel>(
            $"api/tickets/{id}",
            cancellationToken);

        return result;
    }


    public async Task<List<TicketCommentViewModel>> GetTicketCommentsAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty)
        {
            throw new ArgumentException(
                "Ticket ID cannot be empty.",
                nameof(ticketId));
        }

        return await GetAsync<List<TicketCommentViewModel>>(
            $"api/tickets/{ticketId}/comments",
            cancellationToken) ?? [];
    }

    public async Task<List<TicketHistoryViewModel>> GetTicketHistoryAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty)
        {
            throw new ArgumentException(
                "Ticket ID cannot be empty.",
                nameof(ticketId));
        }

        return await GetAsync<List<TicketHistoryViewModel>>(
            $"api/tickets/{ticketId}/history",
            cancellationToken) ?? [];
    }

    public async Task AddTicketCommentAsync(
        Guid ticketId,
        string content,
        bool isInternal,
        CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty)
        {
            throw new ArgumentException(
                "Ticket ID cannot be empty.",
                nameof(ticketId));
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException(
                "Comment content is required.",
                nameof(content));
        }

        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/tickets/{ticketId}/comments");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        request.Content = JsonContent.Create(new
        {
            Content = content.Trim(),
            IsInternal = isInternal
        });

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to add comments.");
        }

        response.EnsureSuccessStatusCode();
    }


    public async Task<List<TicketAttachmentViewModel>> GetTicketAttachmentsAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty)
        {
            throw new ArgumentException(
                "Ticket ID cannot be empty.",
                nameof(ticketId));
        }

        return await GetAsync<List<TicketAttachmentViewModel>>(
            $"api/tickets/{ticketId}/attachments",
            cancellationToken) ?? [];
    }

    public async Task<Guid> UploadTicketAttachmentAsync(
    Guid ticketId,
    IFormFile file,
    CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty)
        {
            throw new ArgumentException(
                "Ticket ID cannot be empty.",
                nameof(ticketId));
        }

        if (file == null || file.Length <= 0)
        {
            throw new ArgumentException("Please select a file.");
        }

        const long maxFileSize = 10 * 1024 * 1024;

        if (file.Length > maxFileSize)
        {
            throw new ArgumentException(
                "File size must not exceed 10 MB.");
        }

        var allowedExtensions = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg",
        ".txt", ".docx", ".xlsx"
    };

        var extension = Path.GetExtension(file.FileName);

        if (!allowedExtensions.Contains(extension))
        {
            throw new ArgumentException(
                "File extension is not allowed.");
        }

        if (Path.GetFileName(file.FileName).Length > 255)
        {
            throw new ArgumentException(
                "File name cannot exceed 255 characters.");
        }

        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        using var content = new MultipartFormDataContent();

        await using var fileStream = file.OpenReadStream();

        using var streamContent = new StreamContent(fileStream);

        streamContent.Headers.ContentType =
            new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(file.ContentType)
                    ? "application/octet-stream"
                    : file.ContentType);

        content.Add(streamContent, "file", Path.GetFileName(file.FileName));

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/tickets/{ticketId}/attachments")
        {
            Content = content
        };

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to upload this attachment.");
        }

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonElement>(
            JsonOptions,
            cancellationToken);

        if (!result.TryGetProperty("attachmentId", out var attachmentIdElement) ||
            !Guid.TryParse(attachmentIdElement.GetString(), out var attachmentId))
        {
            throw new InvalidOperationException(
                "The API did not return a valid attachment ID.");
        }

        return attachmentId;
    }

    public async Task<(byte[] Content, string ContentType, string FileName)>
        DownloadTicketAttachmentAsync(
            Guid ticketId,
            Guid attachmentId,
            CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty || attachmentId == Guid.Empty)
        {
            throw new ArgumentException("Ticket ID and Attachment ID are required.");
        }

        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/tickets/{ticketId}/attachments/{attachmentId}/download");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to download this attachment.");
        }

        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsByteArrayAsync(
            cancellationToken);

        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? "application/octet-stream";

        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName
            ?? "attachment";

        fileName = fileName.Trim('"');

        return (content, contentType, fileName);
    }


    public async Task<List<SelectListItem>> GetCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        var categories = await GetAsync<List<LookupApiResponse>>(
            "api/ticket-categories",
            cancellationToken);

        return categories?
            .Where(x => x.IsActive)
            .Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Name
            })
            .ToList() ?? [];
    }

    public async Task<List<SelectListItem>> GetDepartmentsAsync(
        CancellationToken cancellationToken = default)
    {
        var departments = await GetAsync<List<LookupApiResponse>>(
            "api/departments",
            cancellationToken);

        return departments?
            .Where(x => x.IsActive)
            .Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Name
            })
            .ToList() ?? [];
    }

    public async Task UpdateTicketAsync(
    EditTicketViewModel model,
    CancellationToken cancellationToken = default)
    {
        if (model.Id == Guid.Empty)
        {
            throw new ArgumentException("Ticket ID cannot be empty.");
        }

        var requestBody = new
        {
            model.Title,
            model.Description,
            model.Priority,
            model.CategoryId,
            model.DepartmentId
        };

        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            $"api/tickets/{model.Id}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to update this ticket.");
        }

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(
                JsonOptions,
                cancellationToken);

            throw new InvalidOperationException(
                error?.Message ?? "Unable to update ticket.");
        }

        response.EnsureSuccessStatusCode();
    }

    public async Task UpdateTicketStatusAsync(
        Guid ticketId,
        int status,
        CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket ID cannot be empty.");

        await SendAsync(
            HttpMethod.Patch,
            $"api/tickets/{ticketId}/status",
            new { Status = status },
            cancellationToken);
    }

    private async Task<T?> GetAsync<T>(
        string url,
        CancellationToken cancellationToken)
    {
        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to access ticket data.");
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(
            JsonOptions,
            cancellationToken);
    }

    private async Task SendAsync<T>(
        HttpMethod method,
        string url,
        T body,
        CancellationToken cancellationToken)
    {
        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        using var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        request.Content = JsonContent.Create(body);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to update this ticket.");
        }

        response.EnsureSuccessStatusCode();
    }

    private sealed class LookupApiResponse
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; }
    }


    private sealed class PagedTicketResponse
    {
        public List<TicketApiResponse> Items { get; set; } = [];

        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public int TotalCount { get; set; }
    }

    private sealed class TicketApiResponse
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public int Status { get; set; }

        public int Priority { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string DepartmentName { get; set; } = string.Empty;

        public Guid RequesterId { get; set; }

        public Guid? AssigneeId { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    private sealed class CreateTicketApiResponse
    {
        public Guid Id { get; set; }
    }

    public async Task<List<TicketAssigneeViewModel>> GetActiveITStaffAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<List<TicketAssigneeViewModel>>(
            "api/employees/it-staff",
            cancellationToken) ?? [];
    }

    public async Task<List<TicketAssigneeViewModel>> GetActiveEmployeesAsync(
        CancellationToken cancellationToken = default)
    {
        var employees = await GetAsync<List<TicketAssigneeViewModel>>(
            "api/employees",
            cancellationToken);

        return employees?
            .Where(employee => employee.IsActive)
            .ToList() ?? [];
    }

    public async Task<Guid> CreateTicketAsync(
    CreateTicketViewModel model,
    bool canSelectRequester,
    CancellationToken cancellationToken = default)
    {
        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        var url = "api/tickets";

        if (canSelectRequester)
        {
            if (!model.RequesterId.HasValue ||
                model.RequesterId.Value == Guid.Empty)
            {
                throw new ArgumentException("Requester is required.");
            }

            url += $"?requesterId={model.RequesterId.Value}";
        }

        var requestBody = new
        {
            model.Title,
            model.Description,
            model.Priority,
            CategoryId = model.CategoryId!.Value,
            DepartmentId = model.DepartmentId!.Value
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to create this ticket.");
        }

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CreateTicketApiResponse>(
            JsonOptions,
            cancellationToken);

        if (result is null || result.Id == Guid.Empty)
        {
            throw new InvalidOperationException(
                "API did not return a valid ticket ID.");
        }

        return result.Id;
    }

    public async Task<TicketAssignmentViewModel?> GetAssignmentAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<TicketAssignmentViewModel>(
            $"api/tickets/{ticketId}/assignment",
            cancellationToken);
    }

    public async Task AssignTicketAsync(
        Guid ticketId,
        AssignTicketRequestViewModel model,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(
            HttpMethod.Put,
            $"api/tickets/{ticketId}/assignment",
            model,
            cancellationToken);
    }

    public async Task UnassignTicketAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(
            HttpMethod.Delete,
            $"api/tickets/{ticketId}/assignment",
            new { },
            cancellationToken);
    }
}
