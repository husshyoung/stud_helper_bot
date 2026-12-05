using Microsoft.EntityFrameworkCore;
using stud_helper_bot.Api.Storage;

namespace stud_helper_bot.Api.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        context.Database.Migrate();

        if (context.Categories.Any())
        {
            return;
        }

        var memoryStore = new BotMemoryStore();
        var categories = memoryStore.GetCategories();

        context.Categories.AddRange(categories);
        context.SaveChanges();

        foreach (var category in categories)
        {
            var infos = memoryStore.GetReferenceInfosByCategoryId(category.Id);
            if (infos.Count > 0)
            {
                context.ReferenceInfos.AddRange(infos);
            }
        }

        context.SaveChanges();
    }
}