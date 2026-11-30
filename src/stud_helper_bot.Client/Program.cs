using System.Net.Http.Json;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

// Перевір порт у stud_helper_bot.Api/Properties/launchSettings.json
using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5000") };

while (true)
{
  Console.WriteLine("\n=== stud_helper_bot (v1.0.0) ===");
  Console.WriteLine("1. Переглянути довідкову інформацію (UC-01)");
  Console.WriteLine("0. Вихід");
  Console.Write("Оберіть дію: ");

  var choice = Console.ReadLine()?.Trim();
  if (choice == "0") break;

  if (choice == "1")
  {
    await ShowReferenceInfoAsync(http);
  }
  else
  {
    Console.WriteLine("Невідома команда. Спробуйте ще раз.");
  }
}

static async Task ShowReferenceInfoAsync(HttpClient http)
{
  try
  {
    var categories = await http.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
    if (categories is not null && categories.Count > 0)
    {
      Console.WriteLine("\nДоступні категорії:");
      foreach (var c in categories)
        Console.WriteLine($"  {c.Id}. {c.Title}");
    }

    Console.Write("\nВведіть ID категорії: ");
    if (!int.TryParse(Console.ReadLine(), out var categoryId))
    {
      Console.WriteLine("Помилка: введіть ціле число.");
      return;
    }

    var response = await http.GetAsync($"/api/categories/{categoryId}/info");
    if (response.IsSuccessStatusCode)
    {
      var items = await response.Content.ReadFromJsonAsync<List<ReferenceInfoDto>>() ?? [];
      Console.WriteLine("\n--- Довідкова інформація ---");
      foreach (var item in items)
      {
        Console.WriteLine($"Заголовок: {item.Title}");
        Console.WriteLine($"Опис:      {item.Content}");
        Console.WriteLine($"Джерело:   {item.SourceUrl}");
        Console.WriteLine($"Оновлено:  {item.UpdatedAt:yyyy-MM-dd HH:mm} UTC");
        Console.WriteLine("----------------------------");
      }
    }
    else
    {
      var error = await response.Content.ReadFromJsonAsync<ApiErrorDto>();
      Console.WriteLine($"\nВідмова сервера ({(int)response.StatusCode}): {error?.Message ?? "Помилка запиту"}");
    }
  }
  catch (Exception ex)
  {
    Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
  }
}

record CategoryDto(int Id, string Title);
record ReferenceInfoDto(int Id, int CategoryId, string Title, string Content, string SourceUrl, string Keywords, DateTime UpdatedAt);
record ApiErrorDto(string Code, string Message);