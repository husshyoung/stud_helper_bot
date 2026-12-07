using Microsoft.EntityFrameworkCore;
using stud_helper_bot.Api.Data;
using stud_helper_bot.Api.Domain;
using stud_helper_bot.Api.Models;

namespace stud_helper_bot.Api.Services;

public sealed record PublishCategoryResult(
    bool IsSuccess,
    string Message,
    int? CategoryId = null,
    int? ReferenceInfoId = null);

public interface ICategoryPublishingService
{
  Task<PublishCategoryResult> CreateCategoryWithReferenceAsync(
      string categoryTitle,
      string referenceTitle,
      string content,
      long authorTelegramId,
      CancellationToken cancellationToken = default);
}

public sealed class CategoryPublishingService : ICategoryPublishingService
{
  private readonly AppDbContext _db;

  public CategoryPublishingService(AppDbContext db)
  {
    _db = db;
  }

  public async Task<PublishCategoryResult> CreateCategoryWithReferenceAsync(
      string categoryTitle,
      string referenceTitle,
      string content,
      long authorTelegramId,
      CancellationToken cancellationToken = default)
  {
    // 1. Перевірка предметного правила
    var check = CategoryPublishingRule.Validate(categoryTitle, referenceTitle, content);
    if (check.Outcome == RuleOutcome.Rejected)
    {
      return new PublishCategoryResult(false, check.Message ?? "Операцію відхилено правилом.");
    }

    // 2. Перевірка на дублікат назви категорії в БД
    var normalizedTitle = categoryTitle.Trim();
    var exists = await _db.Categories
        .AnyAsync(c => c.Title.ToLower() == normalizedTitle.ToLower(), cancellationToken);

    if (exists)
    {
      return new PublishCategoryResult(false, $"Категорія «{normalizedTitle}» уже існує.");
    }

    // 3. Підготовка двох пов'язаних записів
    var category = new Category
    {
      Title = normalizedTitle
    };

    var reference = new ReferenceInfo
    {
      Category = category,
      Title = referenceTitle.Trim(),
      Content = content.Trim(),
      AuthorTelegramId = authorTelegramId,
      UpdatedAt = DateTime.UtcNow
    };

    _db.Categories.Add(category);
    _db.ReferenceInfos.Add(reference);

    // 4. Атомарне збереження обох записів в одній транзакції
    await _db.SaveChangesAsync(cancellationToken);

    var statusText = check.Outcome == RuleOutcome.Warning
        ? $"Збережено з попередженням: {check.Message}"
        : "Категорію та перший довідковий запис успішно збережено.";

    return new PublishCategoryResult(true, statusText, category.Id, reference.Id);
  }
}