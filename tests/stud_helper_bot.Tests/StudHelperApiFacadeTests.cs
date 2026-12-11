using System.Net;
using stud_helper_bot.Client.Models;
using stud_helper_bot.Client.Services;
using Xunit;

namespace stud_helper_bot.Tests;

public class StudHelperApiFacadeTests
{
    private static StudHelperApiFacade CreateFacade(FakeHttpHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5000")
        };
        return new StudHelperApiFacade(httpClient);
    }

    //Характеризаційні тести поточної поведінки

    [Fact]
    public async Task GetAllCategoriesAsync_SendsGetToCategoriesEndpoint_AndReturnsSuccessOn200Ok()
    {
        var expected = new[] { new CategoryDto(1, "Деканат") };
        var handler = new FakeHttpHandler(HttpStatusCode.OK, expected);
        var facade = CreateFacade(handler);

        var result = await facade.GetAllCategoriesAsync();

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
        Assert.Equal("/api/categories", handler.LastRequest.RequestUri!.AbsolutePath);

        Assert.True(result.IsSuccess);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.Data);
        Assert.Single(result.Data!);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task GetAllCategoriesAsync_WhenServerReturnsErrorStatus_ReturnsFailure(HttpStatusCode statusCode)
    {
        var errorPayload = new ApiErrorDto("SERVER_ERROR", "Помилка сервера");
        var handler = new FakeHttpHandler(statusCode, errorPayload);
        var facade = CreateFacade(handler);

        var result = await facade.GetAllCategoriesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal((int)statusCode, result.StatusCode);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task SearchContactsAsync_EscapesKeywordInQueryString()
    {
        var handler = new FakeHttpHandler(HttpStatusCode.OK, Array.Empty<ReferenceInfoDto>());
        var facade = CreateFacade(handler);

        await facade.SearchContactsAsync("Кафедра ІТ");

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
        Assert.Equal("/api/contacts", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.Contains("keyword=", handler.LastRequest.RequestUri.Query);
    }

    // --- Тести нової операції ---

    [Fact]
    public async Task GetCategoryInfoAsync_ValidCategoryId_ReturnsSuccessWithItems()
    {
        var items = new[]
        {
            new ReferenceInfoDto(
                Id: 1,
                CategoryId: 3,
                Title: "Графік роботи",
                Content: "Пн–Пт 09:00–17:00",
                SourceUrl: "https://example.com",
                Keywords: "графік,деканат",
                UpdatedAt: DateTime.UtcNow)
        };
        var handler = new FakeHttpHandler(HttpStatusCode.OK, items);
        var facade = CreateFacade(handler);

        var result = await facade.GetCategoryInfoAsync(categoryId: 3);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
        Assert.Equal("/api/categories/3/info", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Single(result.Data!);
    }

    [Fact]
    public async Task GetCategoryInfoAsync_EmptyResult_ReturnsSuccessWithEmptyList()
    {
        var handler = new FakeHttpHandler(HttpStatusCode.OK, Array.Empty<ReferenceInfoDto>());
        var facade = CreateFacade(handler);

        var result = await facade.GetCategoryInfoAsync(categoryId: 99);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Empty(result.Data!);
    }

    [Fact]
    public async Task PublishCategoryAsync_WhenRejectedByServer_ReturnsFailure()
    {
        var request = new PublishCategoryRequestDto(
            CategoryTitle: "АБ",
            ReferenceTitle: "Заголовок",
            Content: "Короткий текст",
            AuthorTelegramId: 123456789);
        var errorPayload = new ApiErrorDto("VALIDATION_ERROR", "Назва категорії занадто коротка");
        var handler = new FakeHttpHandler(HttpStatusCode.BadRequest, errorPayload);
        var facade = CreateFacade(handler);

        var result = await facade.PublishCategoryAsync(request);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("/api/categories/publish", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task SearchContactsAsync_WithSurroundingSpacesAndUpperCase_PreservesEncodedKeywordAndParsesResponse()
    {
        // Підготовка: FakeHttpHandler виступає як stub (повертає фіксовану відповідь) і spy (запам'ятовує запит)
        var expected = new[]
        {
        new ReferenceInfoDto(
            Id: 10,
            CategoryId: 2,
            Title: "Поселення в гуртожиток",
            Content: "Інформація щодо поселення студентів у гуртожиток.",
            SourceUrl: "https://example.com/dorm",
            Keywords: "гуртожиток, поселення",
            UpdatedAt: DateTime.UtcNow)
    };
        var handler = new FakeHttpHandler(HttpStatusCode.OK, expected);
        var facade = CreateFacade(handler);

        // Дія
        var result = await facade.SearchContactsAsync("  ГУРТОЖИТОК  ");

        // Перевірка контракту запиту та десеріалізації відповіді
        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
        Assert.Equal("/api/contacts", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.Contains("keyword=%20%20%D0%93%D0%A3%D0%A0%D0%A2%D0%9E%D0%96%D0%98%D0%A2%D0%9E%D0%9A%20%20", handler.LastRequest.RequestUri.Query);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Single(result.Data!);
        Assert.Equal("Поселення в гуртожиток", result.Data![0].Title);
    }
}