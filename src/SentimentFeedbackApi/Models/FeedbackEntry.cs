namespace SentimentFeedbackApi.Models;

public class FeedbackEntry
{
    public int Id { get; set; }

    public int FormId { get; set; }

    public FeedbackForm? Form { get; set; }

    public string SubmitterName { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    /// <summary>Positive, Neutral, Negative, or Pending until AI runs.</summary>
    public string Sentiment { get; set; } = "Pending";

    public string TopicsJson { get; set; } = "[]";

    public string Summary { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
