using stud_helper_bot.Api.Models;
using stud_helper_bot.Api.Storage;

namespace stud_helper_bot.Api.Services;

public class ReferenceService(BotMemoryStore store)
{
  public List<Category> GetCategories()
  {
    lock (store.SyncRoot)
    {
      return store.Categories.ToList();
    }
  }

  public (List<ReferenceInfo>? Items, ApiError? Error, int StatusCode) GetCategoryInfo(int categoryId)
  {
    if (categoryId <= 0)
    {
      return (
          null,
          new ApiError("invalid_category_id", "Ідентифікатор категорії має бути додатним числом."),
          StatusCodes.Status400BadRequest
      );
    }

    lock (store.SyncRoot)
    {
      var categoryExists = store.Categories.Any(c => c.Id == categoryId);
      if (!categoryExists)
      {
        return (
            null,
            new ApiError("category_not_found", $"Категорію з ID={categoryId} не знайдено."),
            StatusCodes.Status404NotFound
        );
      }

      var items = store.ReferenceInfos
          .Where(r => r.CategoryId == categoryId)
          .ToList();

      if (items.Count == 0)
      {
        return (
            null,
            new ApiError("category_not_found", $"Для категорії з ID={categoryId} довідкова інформація відсутня."),
            StatusCodes.Status404NotFound
        );
      }

      return (items, null, StatusCodes.Status200OK);
    }
  }
}
