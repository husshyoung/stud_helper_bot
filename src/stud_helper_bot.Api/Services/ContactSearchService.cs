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
  private readonly IReferenceRepository _repository;

  public ContactSearchService(IReferenceRepository repository)
  {
    _repository = repository;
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

    var matches = _repository.SearchReferenceInfos(trimmed).ToList();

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
}