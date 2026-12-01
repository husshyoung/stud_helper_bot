namespace stud_helper_bot.Api.Models;

public record CreateQuestionRequest(long StudentTelegramId, string Text);