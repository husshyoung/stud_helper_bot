using System.Net.Http.Json;
using System.Text.Json;
using stud_helper_bot.Client.Models;

namespace stud_helper_bot.Client.Services;

public interface IStudHelperApiFacade
{
  Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
  Task<ApiResponse<IReadOnlyList<CategoryDto>>> GetAllCategoriesAsync(CancellationToken ct = default);
  Task<ApiResponse<IReadOnlyList<ReferenceInfoDto>>> GetCategoryInfoAsync(int categoryId, CancellationToken ct = default);
  Task<ApiResponse<IReadOnlyList<ReferenceInfoDto>>> SearchContactsAsync(string keyword, CancellationToken ct = default);
  Task<ApiResponse<QuestionDto>> CreateQuestionAsync(CreateQuestionRequestDto request, CancellationToken ct = default);
  Task<IReadOnlyList<QuestionDto>> GetAllQuestionsAsync(CancellationToken ct = default);
  Task<ApiResponse<IReadOnlyList<QuestionDto>>> GetStudentQuestionsAsync(long studentTelegramId, CancellationToken ct = default);
  Task<ApiResponse<PublishCategoryResultDto>> PublishCategoryAsync(PublishCategoryRequestDto request, CancellationToken ct = default);
}

public sealed class StudHelperApiFacade : IStudHelperApiFacade
{
  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    PropertyNameCaseInsensitive = true
  };

  private readonly HttpClient _httpClient;

  public StudHelperApiFacade(HttpClient httpClient)
  {
    _httpClient = httpClient;
  }

  public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default)
  {
    var categories = await _httpClient.GetFromJsonAsync<List<CategoryDto>>("/api/categories", JsonOptions, ct);
    return categories ?? [];
  }

  public async Task<ApiResponse<IReadOnlyList<CategoryDto>>> GetAllCategoriesAsync(CancellationToken ct = default)
  {
    using var response = await _httpClient.GetAsync("/api/categories", ct);
    return await ReadListResponseAsync<CategoryDto>(response, ct);
  }

  public async Task<ApiResponse<IReadOnlyList<ReferenceInfoDto>>> GetCategoryInfoAsync(int categoryId, CancellationToken ct = default)
  {
    using var response = await _httpClient.GetAsync($"/api/categories/{categoryId}/info", ct);
    return await ReadListResponseAsync<ReferenceInfoDto>(response, ct);
  }

  public async Task<ApiResponse<IReadOnlyList<ReferenceInfoDto>>> SearchContactsAsync(string keyword, CancellationToken ct = default)
  {
    var url = $"/api/contacts?keyword={Uri.EscapeDataString(keyword)}";
    using var response = await _httpClient.GetAsync(url, ct);
    return await ReadListResponseAsync<ReferenceInfoDto>(response, ct);
  }

  public async Task<ApiResponse<QuestionDto>> CreateQuestionAsync(CreateQuestionRequestDto request, CancellationToken ct = default)
  {
    using var response = await _httpClient.PostAsJsonAsync("/api/questions", request, ct);
    return await ReadSingleResponseAsync<QuestionDto>(response, ct);
  }

  public async Task<IReadOnlyList<QuestionDto>> GetAllQuestionsAsync(CancellationToken ct = default)
  {
    var questions = await _httpClient.GetFromJsonAsync<List<QuestionDto>>("/api/questions", JsonOptions, ct);
    return questions ?? [];
  }

  public async Task<ApiResponse<IReadOnlyList<QuestionDto>>> GetStudentQuestionsAsync(long studentTelegramId, CancellationToken ct = default)
  {
    using var response = await _httpClient.GetAsync($"/api/students/{studentTelegramId}/questions", ct);
    return await ReadListResponseAsync<QuestionDto>(response, ct);
  }

  public async Task<ApiResponse<PublishCategoryResultDto>> PublishCategoryAsync(PublishCategoryRequestDto request, CancellationToken ct = default)
  {
    using var response = await _httpClient.PostAsJsonAsync("/api/categories/publish", request, ct);
    return await ReadSingleResponseAsync<PublishCategoryResultDto>(response, ct);
  }

  private static async Task<ApiResponse<IReadOnlyList<T>>> ReadListResponseAsync<T>(
      HttpResponseMessage response,
      CancellationToken ct)
  {
    var statusCode = (int)response.StatusCode;
    if (response.IsSuccessStatusCode)
    {
      var data = await response.Content.ReadFromJsonAsync<List<T>>(JsonOptions, ct) ?? [];
      return ApiResponse<IReadOnlyList<T>>.Success(statusCode, data);
    }

    var error = await TryReadErrorAsync(response, ct);
    return ApiResponse<IReadOnlyList<T>>.Failure(statusCode, error);
  }

  private static async Task<ApiResponse<T>> ReadSingleResponseAsync<T>(
      HttpResponseMessage response,
      CancellationToken ct)
  {
    var statusCode = (int)response.StatusCode;
    if (response.IsSuccessStatusCode)
    {
      var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
      return ApiResponse<T>.Success(statusCode, data);
    }

    var error = await TryReadErrorAsync(response, ct);
    return ApiResponse<T>.Failure(statusCode, error);
  }

  private static async Task<ApiErrorDto?> TryReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
  {
    try
    {
      return await response.Content.ReadFromJsonAsync<ApiErrorDto>(JsonOptions, ct);
    }
    catch
    {
      return null;
    }
  }
}
