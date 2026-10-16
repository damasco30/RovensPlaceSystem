using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

public sealed class AssistantKnowledgeService(RovensPlaceDbContext database)
{
    public async Task<List<AssistantKnowledgeEntry>> GetEntriesAsync(CancellationToken cancellationToken = default)
    {
        return await database.AssistantKnowledgeEntries
            .AsNoTracking()
            .OrderBy(entry => entry.Question)
            .ToListAsync(cancellationToken);
    }

    public async Task<AssistantKnowledgeEntry> SaveEntryAsync(
        int? id,
        string question,
        string answer,
        CancellationToken cancellationToken = default)
    {
        var cleanQuestion = question.Trim();
        var cleanAnswer = answer.Trim();
        if (cleanQuestion.Length is < 3 or > 250)
            throw new ArgumentException("The question must be between 3 and 250 characters.");
        if (cleanAnswer.Length is < 2 or > 2000)
            throw new ArgumentException("The answer must be between 2 and 2,000 characters.");

        AssistantKnowledgeEntry entry;
        if (id is int existingId)
        {
            entry = await database.AssistantKnowledgeEntries.FindAsync([existingId], cancellationToken)
                ?? throw new InvalidOperationException("That AI information entry could not be found.");
        }
        else
        {
            entry = new AssistantKnowledgeEntry();
            database.AssistantKnowledgeEntries.Add(entry);
        }

        entry.Question = cleanQuestion;
        entry.Answer = cleanAnswer;
        entry.UpdatedAtUtc = DateTime.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
        return entry;
    }

    public async Task<bool> DeleteEntryAsync(int id, CancellationToken cancellationToken = default)
    {
        var entry = await database.AssistantKnowledgeEntries.FindAsync([id], cancellationToken);
        if (entry is null) return false;

        database.AssistantKnowledgeEntries.Remove(entry);
        await database.SaveChangesAsync(cancellationToken);
        return true;
    }
}
