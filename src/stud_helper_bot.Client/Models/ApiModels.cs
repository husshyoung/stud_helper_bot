namespace stud_helper_bot.Client.Models;

public sealed record CategoryDto(int Id, string Title);

public sealed record ReferenceInfoDto(
    int Id,
    int CategoryId,
    string Title,
    string Content,
    string SourceUrl,
    string Keywords,
    DateTime UpdatedAt);

public sealed record CreateQuestionRequestDto(long StudentTelegramId, string Text);

public sealed record QuestionDto(int Id, long StudentTelegramId, string Text, DateTime CreatedAt);

public sealed record ApiErrorDto(string Code, string Message);

public sealed record PublishCategoryRequestDto(
    string CategoryTitle,
    string ReferenceTitle,
    string Content,
    long AuthorTelegramId);

public sealed record PublishCategoryResultDto(
    bool IsSuccess,
    string Message,
    int? CategoryId,
    int? ReferenceInfoId);

public sealed record ApiResponse<T>(
    bool IsSuccess,
    int StatusCode,
    T? Data,
    ApiErrorDto? Error)
{
  public static ApiResponse<T> Success(int statusCode, T? data) =>
      new(true, statusCode, data, null);

  public static ApiResponse<T> Failure(int statusCode, ApiErrorDto? error) =>
      new(false, statusCode, default, error);
}
