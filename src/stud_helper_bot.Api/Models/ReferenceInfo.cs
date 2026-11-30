namespace stud_helper_bot.Api.Models;

public class ReferenceInfo
{
  public int Id { get; set; }
  public int CategoryId { get; set; }
  public string Title { get; set; } = string.Empty;
  public string Content { get; set; } = string.Empty;
  public string SourceUrl { get; set; } = string.Empty;
  public string Keywords { get; set; } = string.Empty;
  public DateTime UpdatedAt { get; set; }
}
