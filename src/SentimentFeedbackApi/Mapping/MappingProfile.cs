using System.Text.Json;
using AutoMapper;
using SentimentFeedbackApi.DTOs;
using SentimentFeedbackApi.Models;

namespace SentimentFeedbackApi.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<FeedbackForm, FeedbackFormDto>()
            .ForMember(d => d.EntryCount, o => o.MapFrom(s => s.Entries.Count));

        CreateMap<FeedbackFormCreateDto, FeedbackForm>();
        CreateMap<FeedbackFormUpdateDto, FeedbackForm>();

        CreateMap<FeedbackEntry, FeedbackEntryDto>()
            .ForMember(d => d.FormTitle, o => o.MapFrom(s => s.Form != null ? s.Form.Title : string.Empty))
            .ForMember(d => d.Topics, o => o.MapFrom(s => DeserializeTopics(s.TopicsJson)));

        CreateMap<FeedbackEntryCreateDto, FeedbackEntry>()
            .ForMember(d => d.Sentiment, o => o.MapFrom(_ => "Pending"))
            .ForMember(d => d.TopicsJson, o => o.MapFrom(_ => "[]"))
            .ForMember(d => d.Summary, o => o.MapFrom(_ => string.Empty));
    }

    private static List<string> DeserializeTopics(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch (JsonException)
        {
            return new List<string>();
        }
    }
}
