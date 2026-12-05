using stud_helper_bot.Api.Models;
using stud_helper_bot.Api.Storage;

namespace stud_helper_bot.Api.Services;

public record QuestionResult(
    bool Success,
    int StatusCode,
    Question? Data,
    ApiError? Error);

public record StudentQuestionsResult(
    bool Success,
    int StatusCode,
    IReadOnlyList<Question>? Items,
    ApiError? Error);
        
public class QuestionService(IQuestionRepository repository)
{
  public QuestionResult Create(CreateQuestionRequest? request)
  {
    if (request is null)
    {
      return new QuestionResult(
          false,
          StatusCodes.Status400BadRequest,
          null,
          new ApiError("invalid_question_text", "Потрібно передати тіло запиту з текстом запитання."));
    }

    if (request.StudentTelegramId <= 0)
    {
      return new QuestionResult(
          false,
          StatusCodes.Status400BadRequest,
          null,
          new ApiError("invalid_student_id", "Некоректний Telegram ID студента. Значення має бути більшим за 0."));
    }

    var normalizedText = request.Text?.Trim() ?? string.Empty;
    if (normalizedText.Length is < 5 or > 500)
    {
      return new QuestionResult(
          false,
          StatusCodes.Status400BadRequest,
          null,
          new ApiError("invalid_question_text", "Текст запитання має містити від 5 до 500 символів."));
    }

    if (repository.ExistsDuplicate(request.StudentTelegramId, normalizedText))
    {
      return new QuestionResult(
          false,
          StatusCodes.Status409Conflict,
          null,
          new ApiError("duplicate_question", "Ви вже надсилали таке саме запитання."));
    }

    var question = new Question
    {
      StudentTelegramId = request.StudentTelegramId,
      Text = normalizedText,
      CreatedAt = DateTime.UtcNow
    };

    var saved = repository.Add(question);

    return new QuestionResult(
        true,
        StatusCodes.Status201Created,
        saved,
        null);
  }

  public IReadOnlyList<Question> GetAll()
  {
    return repository.GetAll();
  }

  public StudentQuestionsResult GetByStudentTelegramId(long studentTelegramId)
  {
    if (studentTelegramId <= 0) 
    {
      return new StudentQuestionsResult(
          false,
          StatusCodes.Status400BadRequest,
          null,
          new ApiError("invalid_student_id", "Некоректний Telegram ID студента. Значення має бути більшим за 0."));
     }
        
    var questions = repository.GetByStudentTelegramId(studentTelegramId);
    return new StudentQuestionsResult(
        true,
        StatusCodes.Status200OK,
        questions,
        null);
  }
}