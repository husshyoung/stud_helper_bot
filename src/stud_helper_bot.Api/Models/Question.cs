namespace stud_helper_bot.Api.Models;

public class Question
{
  public int Id { get; set; }
  public long StudentTelegramId { get; set; }
  public string Text { get; set; } = string.Empty;
  public DateTime CreatedAt { get; set; }
}
