using stud_helper_bot.Api.Models;

public class Category
{
  public int Id { get; set; }
  public string Title { get; set; } = string.Empty;

  public List<ReferenceInfo> ReferenceInfos { get; set; } = new();
}