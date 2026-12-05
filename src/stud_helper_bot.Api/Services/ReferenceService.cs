using stud_helper_bot.Api.Models;
using stud_helper_bot.Api.Storage;

namespace stud_helper_bot.Api.Services;

public class ReferenceService(IReferenceRepository repository)
{
  public List<Category> GetCategories()
  {
    return repository.GetCategories().ToList();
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

    if (!repository.CategoryExists(categoryId))
    {
      return (
          null,
          new ApiError("category_not_found", $"Категорію з ID={categoryId} не знайдено."),
          StatusCodes.Status404NotFound
      );
    }

    var items = repository.GetReferenceInfosByCategoryId(categoryId).ToList();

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