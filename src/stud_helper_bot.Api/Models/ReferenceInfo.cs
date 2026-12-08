public class ReferenceInfo
{
  public int Id { get; set; }
  public int CategoryId { get; set; }
  public Category? Category { get; set; }

  public string Title { get; set; } = string.Empty;
  public string Content { get; set; } = string.Empty;
  public string? SourceUrl { get; set; }
  public string? Keywords { get; set; }
  public long? AuthorTelegramId { get; set; }
  public DateTime UpdatedAt { get; set; }
}