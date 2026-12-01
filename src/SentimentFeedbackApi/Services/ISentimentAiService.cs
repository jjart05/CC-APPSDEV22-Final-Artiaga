using SentimentFeedbackApi.DTOs;

namespace SentimentFeedbackApi.Services;

public interface ISentimentAiService
{
    Task<AnalyzeResultDto> AnalyzeFeedbackAsync(string message);

    Task<string> GenerateExecutiveSummaryAsync(IEnumerable<FeedbackEntryDto> entries);
}
