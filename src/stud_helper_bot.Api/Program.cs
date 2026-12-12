using Microsoft.EntityFrameworkCore;
using stud_helper_bot.Api.Data;
using stud_helper_bot.Api.Models;
using stud_helper_bot.Api.Services;
using stud_helper_bot.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(DbPathHelper.GetConnectionString()));

builder.Services.AddScoped<IReferenceRepository, SqliteReferenceRepository>();
builder.Services.AddScoped<IQuestionRepository, SqliteQuestionRepository>();
builder.Services.AddScoped<ReferenceService>();
builder.Services.AddScoped<ContactSearchService>();
builder.Services.AddScoped<QuestionService>();
builder.Services.AddScoped<ICategoryPublishingService, CategoryPublishingService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    DbInitializer.Initialize(dbContext);
}

app.MapGet("/api/categories", (ReferenceService service) =>
{
    return Results.Ok(service.GetCategories());
});

app.MapGet("/api/categories/{categoryId:int}/info", (int categoryId, ReferenceService service) =>
{
    var (items, error, statusCode) = service.GetCategoryInfo(categoryId);

    return statusCode switch
    {
        StatusCodes.Status200OK => Results.Ok(items),
        StatusCodes.Status400BadRequest => Results.BadRequest(error),
        StatusCodes.Status404NotFound => Results.NotFound(error),
        _ => Results.Problem("Невідома помилка сервера.")
    };
});

app.MapGet("/api/contacts", (string? keyword, ContactSearchService searchService) =>
{
    var result = searchService.Search(keyword);

    return result.StatusCode switch
    {
        200 => Results.Ok(result.Data),
        400 => Results.BadRequest(result.Error),
        404 => Results.NotFound(result.Error),
        _ => Results.StatusCode(result.StatusCode)
    };
});

app.MapPost("/api/questions", (CreateQuestionRequest request, QuestionService service) =>
{
    var result = service.Create(request);

    return result.StatusCode switch
    {
        StatusCodes.Status201Created => Results.Created($"/api/questions/{result.Data!.Id}", result.Data),
        StatusCodes.Status400BadRequest => Results.BadRequest(result.Error),
        StatusCodes.Status409Conflict => Results.Conflict(result.Error),
        _ => Results.StatusCode(result.StatusCode)
    };
});

app.MapGet("/api/questions", (QuestionService service) =>
{
    return Results.Ok(service.GetAll());
});

app.MapGet("/api/students/{studentTelegramId:long}/questions", (long studentTelegramId, QuestionService service) =>
{
    var result = service.GetByStudentTelegramId(studentTelegramId);

    return result.StatusCode switch
    {
        StatusCodes.Status200OK => Results.Ok(result.Items),
        StatusCodes.Status400BadRequest => Results.BadRequest(result.Error),
        _ => Results.StatusCode(result.StatusCode)
    };
});

app.MapPost("/api/categories/publish", async (
    PublishCategoryRequest request,
    ICategoryPublishingService publishingService,
    CancellationToken cancellationToken) =>
{
    var result = await publishingService.CreateCategoryWithReferenceAsync(
        request.CategoryTitle,
        request.ReferenceTitle,
        request.Content,
        request.AuthorTelegramId,
        cancellationToken);

    if (!result.IsSuccess)
    {
        return Results.BadRequest(new ApiError("publish_rejected", result.Message));
    }

    return Results.Created($"/api/categories/{result.CategoryId}/info", result);
});

await app.RunAsync();