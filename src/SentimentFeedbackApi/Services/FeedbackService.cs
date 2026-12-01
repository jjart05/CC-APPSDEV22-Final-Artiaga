using System.Text.Json;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SentimentFeedbackApi.Data;
using SentimentFeedbackApi.DTOs;
using SentimentFeedbackApi.Models;

namespace SentimentFeedbackApi.Services;

public class FeedbackService : IFeedbackService
{
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public FeedbackService(AppDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<List<FeedbackFormDto>> GetFormsAsync()
    {
        var forms = await _context.FeedbackForms
            .Include(f => f.Entries)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return _mapper.Map<List<FeedbackFormDto>>(forms);
    }

    public async Task<FeedbackFormDto?> GetFormAsync(int id)
    {
        var form = await _context.FeedbackForms
            .Include(f => f.Entries)
            .FirstOrDefaultAsync(f => f.Id == id);

        return form is null ? null : _mapper.Map<FeedbackFormDto>(form);
    }

    public async Task<FeedbackFormDto> CreateFormAsync(FeedbackFormCreateDto dto)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var form = _mapper.Map<FeedbackForm>(dto);
            _context.FeedbackForms.Add(form);
            _context.AuditLogs.Add(new AuditLog
            {
                Action = $"Created feedback form: {form.Title}"
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return _mapper.Map<FeedbackFormDto>(form);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<FeedbackFormDto?> UpdateFormAsync(int id, FeedbackFormUpdateDto dto)
    {
        var form = await _context.FeedbackForms
            .Include(f => f.Entries)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (form is null)
        {
            return null;
        }

        form.Title = dto.Title;
        form.Description = dto.Description;
        form.Department = dto.Department;
        form.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return _mapper.Map<FeedbackFormDto>(form);
    }

    public async Task<bool> DeleteFormAsync(int id)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var form = await _context.FeedbackForms
                .Include(f => f.Entries)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (form is null)
            {
                return false;
            }

            _context.FeedbackEntries.RemoveRange(form.Entries);
            _context.FeedbackForms.Remove(form);
            _context.AuditLogs.Add(new AuditLog
            {
                Action = $"Deleted feedback form '{form.Title}' and {form.Entries.Count} entries"
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<FeedbackEntryDto>> GetEntriesAsync(int? formId = null)
    {
        var query = _context.FeedbackEntries
            .Include(e => e.Form)
            .AsQueryable();

        if (formId.HasValue)
        {
            query = query.Where(e => e.FormId == formId.Value);
        }

        var entries = await query
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();

        return _mapper.Map<List<FeedbackEntryDto>>(entries);
    }

    public async Task<FeedbackEntryDto?> GetEntryAsync(int id)
    {
        var entry = await _context.FeedbackEntries
            .Include(e => e.Form)
            .FirstOrDefaultAsync(e => e.Id == id);

        return entry is null ? null : _mapper.Map<FeedbackEntryDto>(entry);
    }

    public async Task<FeedbackEntryDto> CreateEntryAsync(FeedbackEntryCreateDto dto)
    {
        var formExists = await _context.FeedbackForms.AnyAsync(f => f.Id == dto.FormId && f.IsActive);
        if (!formExists)
        {
            throw new InvalidOperationException("Feedback form was not found or is inactive.");
        }

        var entry = _mapper.Map<FeedbackEntry>(dto);
        _context.FeedbackEntries.Add(entry);
        await _context.SaveChangesAsync();

        await _context.Entry(entry).Reference(e => e.Form).LoadAsync();
        return _mapper.Map<FeedbackEntryDto>(entry);
    }

    public async Task<FeedbackEntryDto?> UpdateEntryAsync(int id, FeedbackEntryUpdateDto dto)
    {
        var entry = await _context.FeedbackEntries
            .Include(e => e.Form)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (entry is null)
        {
            return null;
        }

        entry.SubmitterName = dto.SubmitterName;
        entry.Message = dto.Message;
        // Message changed — clear previous AI result so it can be re-analyzed.
        entry.Sentiment = "Pending";
        entry.TopicsJson = "[]";
        entry.Summary = string.Empty;

        await _context.SaveChangesAsync();
        return _mapper.Map<FeedbackEntryDto>(entry);
    }

    public async Task<bool> DeleteEntryAsync(int id)
    {
        var entry = await _context.FeedbackEntries.FindAsync(id);
        if (entry is null)
        {
            return false;
        }

        _context.FeedbackEntries.Remove(entry);
        _context.AuditLogs.Add(new AuditLog
        {
            Action = $"Deleted feedback entry #{id}"
        });
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<FeedbackEntryDto?> SaveAnalysisAsync(int id, AnalyzeResultDto analysis)
    {
        var entry = await _context.FeedbackEntries
            .Include(e => e.Form)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (entry is null)
        {
            return null;
        }

        entry.Sentiment = analysis.Sentiment;
        entry.TopicsJson = JsonSerializer.Serialize(analysis.Topics);
        entry.Summary = analysis.Summary;

        await _context.SaveChangesAsync();
        return _mapper.Map<FeedbackEntryDto>(entry);
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        var entries = await _context.FeedbackEntries
            .Include(e => e.Form)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();

        var mapped = _mapper.Map<List<FeedbackEntryDto>>(entries);

        return new DashboardStatsDto
        {
            TotalForms = await _context.FeedbackForms.CountAsync(),
            TotalEntries = entries.Count,
            PositiveCount = entries.Count(e => e.Sentiment.Equals("Positive", StringComparison.OrdinalIgnoreCase)),
            NeutralCount = entries.Count(e => e.Sentiment.Equals("Neutral", StringComparison.OrdinalIgnoreCase)),
            NegativeCount = entries.Count(e => e.Sentiment.Equals("Negative", StringComparison.OrdinalIgnoreCase)),
            PendingCount = entries.Count(e => e.Sentiment.Equals("Pending", StringComparison.OrdinalIgnoreCase)),
            RecentEntries = mapped.Take(8).ToList()
        };
    }
}
