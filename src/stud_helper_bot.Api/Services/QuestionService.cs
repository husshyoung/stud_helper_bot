using stud_helper_bot.Api.Models;
using stud_helper_bot.Api.Storage;

namespace stud_helper_bot.Api.Services;

public record QuestionResult(
    bool Success,
    int StatusCode,
    Question? Data,
    ApiError? Error);

public class QuestionService(BotMemoryStore store)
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

        lock (store.SyncRoot)
        {
            var isDuplicate = store.Questions.Any(q =>
                q.StudentTelegramId == request.StudentTelegramId &&
                string.Equals(q.Text.Trim(), normalizedText, StringComparison.OrdinalIgnoreCase));

            if (isDuplicate)
            {
                return new QuestionResult(
                    false,
                    StatusCodes.Status409Conflict,
                    null,
                    new ApiError("duplicate_question", "Ви вже надсилали таке саме запитання."));
            }

            var nextId = store.Questions.Count == 0 ? 1 : store.Questions.Max(q => q.Id) + 1;

            var question = new Question
            {
                Id = nextId,
                StudentTelegramId = request.StudentTelegramId,
                Text = normalizedText,
                CreatedAt = DateTime.UtcNow
            };

            store.Questions.Add(question);

            return new QuestionResult(
                true,
                StatusCodes.Status201Created,
                question,
                null);
        }
    }

    public IReadOnlyList<Question> GetAll()
    {
        lock (store.SyncRoot)
        {
            return store.Questions.ToList();
        }
    }
}