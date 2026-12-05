using stud_helper_bot.Api.Models;

namespace stud_helper_bot.Api.Storage;

public interface IReferenceRepository
{
	IReadOnlyList<Category> GetCategories();
	bool CategoryExists(int categoryId);
	IReadOnlyList<ReferenceInfo> GetReferenceInfosByCategoryId(int categoryId);
	IReadOnlyList<ReferenceInfo> SearchReferenceInfos(string keyword);
}