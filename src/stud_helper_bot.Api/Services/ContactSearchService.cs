using stud_helper_bot.Api.Models;
using stud_helper_bot.Api.Storage;

namespace stud_helper_bot.Api.Services;

public record ContactSearchResult(
    bool IsSuccess,
    int StatusCode,
    List<ReferenceInfo>? Data = null,
    ApiError? Error = null);

public class ContactSearchService
{
    private readonly BotMemoryStore _store;

    public ContactSearchService(BotMemoryStore store)
    {
        _store = store;
    }

    public ContactSearchResult Search(string? keyword)
    {
        var trimmed = keyword?.Trim();

        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length < 2)
        {
            return new ContactSearchResult(
                IsSuccess: false,
                StatusCode: 400,
                Error: new ApiError(
                    "invalid_keyword",
                    "Ключове слово не може бути порожнім і має містити щонайменше 2 символи."));
        }

        List<ReferenceInfo> matches;

        lock (_store.SyncRoot)
        {
            matches = _store.ReferenceInfos
                .Where(info =>
                    ContainsIgnoreCase(info.Title, trimmed) ||
                    ContainsIgnoreCase(info.Content, trimmed) ||
                    ContainsIgnoreCase(info.Keywords, trimmed))
                .ToList();
        }

        if (matches.Count == 0)
        {
            return new ContactSearchResult(
                IsSuccess: false,
                StatusCode: 404,
                Error: new ApiError(
                    "contacts_not_found",
                    $"За запитом «{trimmed}» контактів не знайдено."));
        }

        return new ContactSearchResult(
            IsSuccess: true,
            StatusCode: 200,
            Data: matches);
    }

    private static bool ContainsIgnoreCase(string? source, string value)
    {
        return !string.IsNullOrEmpty(source) &&
               source.Contains(value, StringComparison.OrdinalIgnoreCase);
    }
}