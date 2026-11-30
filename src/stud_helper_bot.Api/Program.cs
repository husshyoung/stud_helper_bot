using stud_helper_bot.Api.Services;
using stud_helper_bot.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<BotMemoryStore>();
builder.Services.AddScoped<ReferenceService>();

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

app.Run();