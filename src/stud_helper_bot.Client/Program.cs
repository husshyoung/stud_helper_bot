using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5000") };

while (true)
{
    Console.WriteLine("\nstud_helper_bot (v1.0.0)");
    Console.WriteLine("1. Переглянути довідкову інформацію (UC-01)");
    Console.WriteLine("2. Пошук контактів за ключовим словом (UC-02)");
    Console.WriteLine("0. Вихід");
    Console.Write("Оберіть дію: ");

    var choice = Console.ReadLine()?.Trim();
    if (choice == "0") break;

    if (choice == "1")
    {
        await ShowReferenceInfoAsync(http);
    }
    else if (choice == "2")
    {
        await SearchContactsAsync(http);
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
            Console.WriteLine("\nДовідкова інформація");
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

static async Task SearchContactsAsync(HttpClient httpClient)
{
    try
    {
        Console.Write("Введіть ключове слово для пошуку (наприклад, деканат, комендант, оплата): ");
        var keyword = Console.ReadLine() ?? string.Empty;

        var url = $"/api/contacts?keyword={Uri.EscapeDataString(keyword)}";
        var response = await httpClient.GetAsync(url);

        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        if (response.IsSuccessStatusCode)
        {
            var contacts = await response.Content.ReadFromJsonAsync<List<ReferenceInfoDto>>(jsonOptions);
            Console.WriteLine($"\nЗнайдено записів: {contacts?.Count ?? 0}");
            Console.WriteLine(new string('-', 50));

            if (contacts != null)
            {
                foreach (var item in contacts)
                {
                    Console.WriteLine($"Заголовок: {item.Title}");
                    Console.WriteLine($"Інформація: {item.Content}");
                    Console.WriteLine($"Джерело: {item.SourceUrl}");
                    Console.WriteLine($"Оновлено: {item.UpdatedAt:dd.MM.yyyy HH:mm}");
                    Console.WriteLine(new string('-', 50));
                }
            }
        }
        else
        {
            var error = await response.Content.ReadFromJsonAsync<ApiErrorDto>(jsonOptions);
            Console.WriteLine($"\n[Помилка {(int)response.StatusCode}] {error?.Code}: {error?.Message}\n");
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