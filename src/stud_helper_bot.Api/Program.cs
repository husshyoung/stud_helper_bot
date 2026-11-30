using stud_helper_bot.Api.Services;
using stud_helper_bot.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<BotMemoryStore>();
builder.Services.AddScoped<ReferenceService>();
builder.Services.AddSingleton<ContactSearchService>();

var app = builder.Build();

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
app.Run();