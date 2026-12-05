using Microsoft.EntityFrameworkCore;
using stud_helper_bot.Api.Data;
using stud_helper_bot.Api.Models;

namespace stud_helper_bot.Api.Storage;

public class SqliteQuestionRepository : IQuestionRepository
{
    private readonly AppDbContext _context;

    public SqliteQuestionRepository(AppDbContext context)
    {
        _context = context;
    }

    public bool ExistsDuplicate(long studentTelegramId, string normalizedText)
    {
        return _context.Questions
            .AsNoTracking()
            .Where(q => q.StudentTelegramId == studentTelegramId)
            .AsEnumerable()
            .Any(q => string.Equals(q.Text.Trim(), normalizedText, StringComparison.OrdinalIgnoreCase));
    }

    public Question Add(Question question)
    {
        _context.Questions.Add(question);
        _context.SaveChanges();
        return question;
    }

    public IReadOnlyList<Question> GetAll()
    {
        return _context.Questions
            .AsNoTracking()
            .OrderByDescending(q => q.CreatedAt)
            .ToList();
    }

    public IReadOnlyList<Question> GetByStudentTelegramId(long studentTelegramId)
    {
        return _context.Questions
            .AsNoTracking()
            .Where(q => q.StudentTelegramId == studentTelegramId)
            .OrderByDescending(q => q.CreatedAt)
            .ToList();
    }
}