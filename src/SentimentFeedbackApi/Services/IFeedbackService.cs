using SentimentFeedbackApi.DTOs;

namespace SentimentFeedbackApi.Services;

public interface IFeedbackService
{
    Task<List<FeedbackFormDto>> GetFormsAsync();

    Task<FeedbackFormDto?> GetFormAsync(int id);

    Task<FeedbackFormDto> CreateFormAsync(FeedbackFormCreateDto dto);

    Task<FeedbackFormDto?> UpdateFormAsync(int id, FeedbackFormUpdateDto dto);

    Task<bool> DeleteFormAsync(int id);

    Task<List<FeedbackEntryDto>> GetEntriesAsync(int? formId = null);

    Task<FeedbackEntryDto?> GetEntryAsync(int id);

    Task<FeedbackEntryDto> CreateEntryAsync(FeedbackEntryCreateDto dto);

    Task<FeedbackEntryDto?> UpdateEntryAsync(int id, FeedbackEntryUpdateDto dto);

    Task<bool> DeleteEntryAsync(int id);

    Task<FeedbackEntryDto?> SaveAnalysisAsync(int id, AnalyzeResultDto analysis);

    Task<DashboardStatsDto> GetDashboardStatsAsync();
}
