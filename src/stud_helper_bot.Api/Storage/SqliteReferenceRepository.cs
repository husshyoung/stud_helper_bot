using Microsoft.EntityFrameworkCore;
using stud_helper_bot.Api.Data;
using stud_helper_bot.Api.Models;

namespace stud_helper_bot.Api.Storage;

public class SqliteReferenceRepository : IReferenceRepository
{
    private readonly AppDbContext _context;

    public SqliteReferenceRepository(AppDbContext context)
    {
        _context = context;
    }

    public IReadOnlyList<Category> GetCategories()
    {
        return _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .ToList();
    }

    public bool CategoryExists(int categoryId)
    {
        return _context.Categories
            .AsNoTracking()
            .Any(c => c.Id == categoryId);
    }

    public IReadOnlyList<ReferenceInfo> GetReferenceInfosByCategoryId(int categoryId)
    {
        return _context.ReferenceInfos
            .AsNoTracking()
            .Where(r => r.CategoryId == categoryId)
            .OrderBy(r => r.Id)
            .ToList();
    }

    public IReadOnlyList<ReferenceInfo> SearchReferenceInfos(string keyword)
    {

    if (string.IsNullOrWhiteSpace(keyword))
    {
      return Array.Empty<ReferenceInfo>();
    }

    var normalized = keyword.Trim();

        return _context.ReferenceInfos
            .AsNoTracking()
            .AsEnumerable()
            .Where(r =>
                r.Title.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
                r.Content.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(r.Keywords) &&
                 r.Keywords.Contains(normalized, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
}