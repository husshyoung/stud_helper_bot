namespace stud_helper_bot.Api.Models;

public sealed record PublishCategoryRequest(
    string CategoryTitle,
    string ReferenceTitle,
    string Content,
    long AuthorTelegramId);