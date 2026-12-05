using stud_helper_bot.Api.Models;

namespace stud_helper_bot.Api.Storage;

public interface IQuestionRepository
{
  bool ExistsDuplicate(long studentTelegramId, string normalizedText);
  Question Add(Question question);
  IReadOnlyList<Question> GetAll();
  IReadOnlyList<Question> GetByStudentTelegramId(long studentTelegramId);
}