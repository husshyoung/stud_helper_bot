using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using stud_helper_bot.Api.Data;
using stud_helper_bot.Api.Models;
using stud_helper_bot.Api.Storage;
using Xunit;

namespace stud_helper_bot.Tests;

public class GuideSearchRegressionTests
{
    [Fact]
    public async Task SearchReferenceInfos_WithSpacesAndDifferentCase_ReturnsMatchingItemAndKeepsSqliteUnchanged()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"stud_helper_lr8_{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;

        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var category = new Category { Title = "Побут" };
        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync();

        var seededItem = new ReferenceInfo
        {
            CategoryId = category.Id,
            Title = "Поселення в гуртожиток",
            Content = "Інформація щодо поселення студентів у гуртожиток.",
            Keywords = "гуртожиток, поселення"
        };
        dbContext.ReferenceInfos.Add(seededItem);
        await dbContext.SaveChangesAsync();

        var initialCount = await dbContext.ReferenceInfos.CountAsync();
        var initialTitle = seededItem.Title;

        var repository = new SqliteReferenceRepository(dbContext);
        const string keyword = "  ГУРТОЖИТОК  ";
        
        var results = repository.SearchReferenceInfos(keyword);
        
        Assert.Contains(results, item => item.Title == "Поселення в гуртожиток");

        // Перевірка незмінності даних в окремій тестовій БД SQLite після виклику
        await using var verifyContext = new AppDbContext(options);
        var countAfter = await verifyContext.ReferenceInfos.CountAsync();
        var itemAfter = await verifyContext.ReferenceInfos.FirstAsync(r => r.Id == seededItem.Id);

        Assert.Equal(initialCount, countAfter);
        Assert.Equal(initialTitle, itemAfter.Title);

        // Прибирання тимчасового файлу БД
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath))
        {
            File.Delete(dbPath);
        }
    }
}