using stud_helper_bot.Api.Models;

namespace stud_helper_bot.Api.Storage;

public class BotMemoryStore : IReferenceRepository, IQuestionRepository
{
  public object SyncRoot { get; } = new();

  public List<Category> Categories { get; } =
  [
      new Category { Id = 1, Title = "Навчання" },
        new Category { Id = 2, Title = "Гуртожиток" }
  ];

  public List<ReferenceInfo> ReferenceInfos { get; } =
  [
      new ReferenceInfo
        {
            Id = 1,
            CategoryId = 1,
            Title = "Деканат факультету та розклад занять",
            Content = "Деканат працює з 09:00 до 17:00, корпус 18, каб. 305. Телефон: +38 (044) 204-90-00.",
            SourceUrl = "https://kpi.ua/schedule",
            Keywords = "деканат, розклад, навчання, дзвінки",
            UpdatedAt = new DateTime(2026, 11, 15, 10, 0, 0, DateTimeKind.Utc)
        },
        new ReferenceInfo
        {
            Id = 2,
            CategoryId = 1,
            Title = "Реквізити для оплати навчання",
            Content = "Оплата за контрактну форму навчання здійснюється за реквізитами КПІ ім. Ігоря Сікорського.",
            SourceUrl = "https://kpi.ua/payment",
            Keywords = "оплата, реквізити, контракт, бухгалтерія",
            UpdatedAt = new DateTime(2026, 11, 10, 12, 30, 0, DateTimeKind.Utc)
        },
        new ReferenceInfo
        {
            Id = 3,
            CategoryId = 2,
            Title = "Комендант гуртожитку та правила поселення",
            Content = "Комендант гуртожитку №7 приймає щодня з 10:00 до 16:00, 1 поверх. Тел.: +38 (044) 204-85-12.",
            SourceUrl = "https://studmisto.kpi.ua",
            Keywords = "комендант, гуртожиток, поселення, перепустка, оплата",
            UpdatedAt = new DateTime(2026, 11, 18, 14, 0, 0, DateTimeKind.Utc)
        }
  ];

  public List<Question> Questions { get; } = [];

  public IReadOnlyList<Category> GetCategories()
  {
    lock (SyncRoot)
    {
      return Categories.ToList();
    }
  }

  public bool CategoryExists(int categoryId)
  {
    lock (SyncRoot)
    {
      return Categories.Any(c => c.Id == categoryId);
    }
  }

  public IReadOnlyList<ReferenceInfo> GetReferenceInfosByCategoryId(int categoryId)
  {
    lock (SyncRoot)
    {
      return ReferenceInfos
          .Where(r => r.CategoryId == categoryId)
          .ToList();
    }
  }

  public IReadOnlyList<ReferenceInfo> SearchReferenceInfos(string keyword)
  {
    lock (SyncRoot)
    {
      return ReferenceInfos
          .Where(info =>
              ContainsIgnoreCase(info.Title, keyword) ||
              ContainsIgnoreCase(info.Content, keyword) ||
              ContainsIgnoreCase(info.Keywords, keyword))
          .ToList();
    }
  }

  public bool ExistsDuplicate(long studentTelegramId, string normalizedText)
  {
    lock (SyncRoot)
    {
      return Questions.Any(q =>
          q.StudentTelegramId == studentTelegramId &&
          string.Equals(q.Text.Trim(), normalizedText, StringComparison.OrdinalIgnoreCase));
    }
  }

  public Question Add(Question question)
  {
    lock (SyncRoot)
    {
      if (question.Id == 0)
      {
        question.Id = Questions.Count == 0 ? 1 : Questions.Max(q => q.Id) + 1;
      }

      Questions.Add(question);
      return question;
    }
  }

  public IReadOnlyList<Question> GetAll()
  {
    lock (SyncRoot)
    {
      return Questions.ToList();
    }
  }

  public IReadOnlyList<Question> GetByStudentTelegramId(long studentTelegramId)
  {
    lock (SyncRoot)
    {
      return Questions
          .Where(q => q.StudentTelegramId == studentTelegramId)
          .OrderByDescending(q => q.CreatedAt)
          .ToList();
    }
  }

  private static bool ContainsIgnoreCase(string? source, string value)
  {
    return !string.IsNullOrEmpty(source) &&
           source.Contains(value, StringComparison.OrdinalIgnoreCase);
  }
}