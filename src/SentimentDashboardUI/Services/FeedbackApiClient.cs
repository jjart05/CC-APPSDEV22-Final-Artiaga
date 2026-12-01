using System.Net.Http.Json;
using SentimentDashboardUI.Models;

namespace SentimentDashboardUI.Services;

public class FeedbackApiClient
{
    private readonly HttpClient _http;

    public FeedbackApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<FeedbackFormDto>> GetFormsAsync()
    {
        var result = await _http.GetFromJsonAsync<List<FeedbackFormDto>>("api/forms");
        return result ?? new List<FeedbackFormDto>();
    }

    public async Task<FeedbackFormDto?> CreateFormAsync(FeedbackFormCreateDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/forms", dto);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<FeedbackFormDto>();
    }

    public async Task<FeedbackFormDto?> UpdateFormAsync(int id, FeedbackFormUpdateDto dto)
    {
        var response = await _http.PutAsJsonAsync($"api/forms/{id}", dto);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<FeedbackFormDto>();
    }

    public async Task<bool> DeleteFormAsync(int id)
    {
        var response = await _http.DeleteAsync($"api/forms/{id}");
        return response.IsSuccessStatusCode;
    }

    public async Task<List<FeedbackEntryDto>> GetEntriesAsync(int? formId = null)
    {
        var url = formId.HasValue ? $"api/feedback?formId={formId}" : "api/feedback";
        var result = await _http.GetFromJsonAsync<List<FeedbackEntryDto>>(url);
        return result ?? new List<FeedbackEntryDto>();
    }

    public async Task<FeedbackEntryDto?> GetEntryAsync(int id)
    {
        return await _http.GetFromJsonAsync<FeedbackEntryDto>($"api/feedback/{id}");
    }

    public async Task<(FeedbackEntryDto? Entry, string? Error)> CreateEntryAsync(FeedbackEntryCreateDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/feedback", dto);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            return (null, body);
        }

        var entry = await response.Content.ReadFromJsonAsync<FeedbackEntryDto>();
        return (entry, null);
    }

    public async Task<FeedbackEntryDto?> UpdateEntryAsync(int id, FeedbackEntryUpdateDto dto)
    {
        var response = await _http.PutAsJsonAsync($"api/feedback/{id}", dto);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<FeedbackEntryDto>();
    }

    public async Task<bool> DeleteEntryAsync(int id)
    {
        var response = await _http.DeleteAsync($"api/feedback/{id}");
        return response.IsSuccessStatusCode;
    }

    public async Task<(FeedbackEntryDto? Entry, string? Error)> AnalyzeAsync(int id)
    {
        var response = await _http.PostAsync($"api/feedback/{id}/analyze", null);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            return (null, body);
        }

        var entry = System.Text.Json.JsonSerializer.Deserialize<FeedbackEntryDto>(
            body,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return (entry, null);
    }

    public async Task<DashboardStatsDto?> GetDashboardStatsAsync()
    {
        var stats = await _http.GetFromJsonAsync<DashboardStatsDto>("api/dashboard/stats");
        return stats ?? new DashboardStatsDto();
    }

    public async Task<(DashboardStatsDto? Stats, string? Error)> GenerateExecutiveSummaryAsync()
    {
        var response = await _http.PostAsync("api/dashboard/summary", null);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            return (null, body);
        }

        var stats = System.Text.Json.JsonSerializer.Deserialize<DashboardStatsDto>(
            body,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return (stats, null);
    }
}
