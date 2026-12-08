using stud_helper_bot.Api.Domain;
using Xunit;

namespace stud_helper_bot.Tests;

public class CategoryPublishingRuleTests
{
    [Fact]
    public void Validate_ValidNormalInput_ReturnsAllowed()
    {
        var result = CategoryPublishingRule.Validate(
            categoryTitle: "Деканат",
            referenceTitle: "Графік роботи",
            content: "Понеділок–п'ятниця з 09:00 до 17:00, ауд. 204.");

        Assert.Equal(RuleOutcome.Allowed, result.Outcome);
        Assert.Null(result.Message);
    }

    [Theory]
    [InlineData("ІТН", "Заголовок", "123456789012345")]
    [InlineData("  ІТН  ", "Заголовок", "  123456789012345  ")]
    public void Validate_BoundaryAllowedValues_ReturnsAllowed(
        string categoryTitle,
        string referenceTitle,
        string content)
    {
        var result = CategoryPublishingRule.Validate(categoryTitle, referenceTitle, content);

        Assert.Equal(RuleOutcome.Allowed, result.Outcome);
        Assert.Null(result.Message);
    }

    [Theory]
    [InlineData("Каб. 101")]
    [InlineData("12345678901234")]
    [InlineData("  12345678901234  ")]
    public void Validate_ShortContent_ReturnsWarning(string shortContent)
    {
        var result = CategoryPublishingRule.Validate(
            categoryTitle: "Контакти",
            referenceTitle: "Аудиторія",
            content: shortContent);

        Assert.Equal(RuleOutcome.Warning, result.Outcome);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("АБ")]
    [InlineData("  АБ  ")]
    public void Validate_InvalidCategoryTitle_ReturnsRejected(string invalidCategory)
    {
        var result = CategoryPublishingRule.Validate(
            categoryTitle: invalidCategory,
            referenceTitle: "Заголовок",
            content: "Повний текст довідки довжиною більше п'ятнадцяти символів.");

        Assert.Equal(RuleOutcome.Rejected, result.Outcome);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }

    [Theory]
    [InlineData("", "Повний текст довідки для перевірки правила.")]
    [InlineData("   ", "Повний текст довідки для перевірки правила.")]
    [InlineData("Заголовок", "")]
    [InlineData("Заголовок", "   ")]
    public void Validate_EmptyReferenceTitleOrContent_ReturnsRejected(
        string referenceTitle,
        string content)
    {
        var result = CategoryPublishingRule.Validate(
            categoryTitle: "Навчання",
            referenceTitle: referenceTitle,
            content: content);

        Assert.Equal(RuleOutcome.Rejected, result.Outcome);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }
}