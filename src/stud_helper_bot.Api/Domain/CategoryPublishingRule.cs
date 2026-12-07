namespace stud_helper_bot.Api.Domain;

public enum RuleOutcome
{
  Allowed,
  Warning,
  Rejected
}

public sealed record RuleCheckResult(RuleOutcome Outcome, string? Message = null);

public static class CategoryPublishingRule
{
  public static RuleCheckResult Validate(string categoryTitle, string referenceTitle, string content)
  {
    if (string.IsNullOrWhiteSpace(categoryTitle) || categoryTitle.Trim().Length < 3)
    {
      return new RuleCheckResult(
          RuleOutcome.Rejected,
          "Назва категорії має містити щонайменше 3 символи.");
    }

    if (string.IsNullOrWhiteSpace(referenceTitle) || string.IsNullOrWhiteSpace(content))
    {
      return new RuleCheckResult(
          RuleOutcome.Rejected,
          "Заголовок і текст довідки не можуть бути порожніми.");
    }

    if (content.Trim().Length < 15)
    {
      return new RuleCheckResult(
          RuleOutcome.Warning,
          "Текст довідки короткий (менше 15 символів), але запис збережено.");
    }

    return new RuleCheckResult(RuleOutcome.Allowed);
  }
}