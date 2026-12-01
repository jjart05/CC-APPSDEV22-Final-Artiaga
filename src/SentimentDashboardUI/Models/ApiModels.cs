using System.ComponentModel.DataAnnotations;

namespace SentimentDashboardUI.Models;

public class LoginRequest
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}

public class FeedbackFormDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public int EntryCount { get; set; }
}

public class FeedbackFormCreateDto
{
    [Required, StringLength(120, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Department { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class FeedbackFormUpdateDto
{
    [Required, StringLength(120, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Department { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class FeedbackEntryDto
{
    public int Id { get; set; }

    public int FormId { get; set; }

    public string FormTitle { get; set; } = string.Empty;

    public string SubmitterName { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string Sentiment { get; set; } = "Pending";

    public List<string> Topics { get; set; } = new();

    public string Summary { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}

public class FeedbackEntryCreateDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int FormId { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string SubmitterName { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 10)]
    public string Message { get; set; } = string.Empty;
}

public class FeedbackEntryUpdateDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string SubmitterName { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 10)]
    public string Message { get; set; } = string.Empty;
}

public class DashboardStatsDto
{
    public int TotalForms { get; set; }

    public int TotalEntries { get; set; }

    public int PositiveCount { get; set; }

    public int NeutralCount { get; set; }

    public int NegativeCount { get; set; }

    public int PendingCount { get; set; }

    public List<FeedbackEntryDto> RecentEntries { get; set; } = new();

    public string? ExecutiveSummary { get; set; }
}
