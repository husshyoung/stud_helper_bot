using stud_helper_bot.Api.Services;
using stud_helper_bot.Api.Storage;
using Xunit;

namespace stud_helper_bot.Tests;

public class ContactSearchServiceTests
{
    [Fact]
    public void Search_ValidKeyword_Returns200AndMatchingContacts()
    {
        var store = new BotMemoryStore();
        var service = new ContactSearchService(store);
        
        var result = service.Search("оплата");
        
        Assert.True(result.IsSuccess);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.Data);
        Assert.NotEmpty(result.Data);
        Assert.Null(result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("а")]
    public void Search_EmptyOrTooShortKeyword_Returns400InvalidKeyword(string? keyword)
    {
        var store = new BotMemoryStore();
        var service = new ContactSearchService(store);
        
        var result = service.Search(keyword);
        
        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal("invalid_keyword", result.Error.Code);
    }

    [Fact]
    public void Search_NonExistentKeyword_Returns404ContactsNotFound()
    {
        var store = new BotMemoryStore();
        var service = new ContactSearchService(store);
        
        var result = service.Search("неіснуючий_контакт_xyz123");
        
        Assert.False(result.IsSuccess);
        Assert.Equal(404, result.StatusCode);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal("contacts_not_found", result.Error.Code);
    }
}