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
    Console.WriteLine("3. Надіслати запитання адміністратору (UC-03)");
    Console.WriteLine("4. Переглянути надіслані запитання (UC-03)");
    Console.WriteLine("5. Переглянути мої запитання за Telegram ID (S1)");
    Console.WriteLine("6. Створити категорію та довідковий запис (S2)");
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
    else if (choice == "3")
    {
        await SubmitQuestionAsync(http);
    }
    else if (choice == "4")
    {
        await ShowQuestionsAsync(http);
    }
    else if (choice == "5")
    {
        await ShowStudentQuestionsAsync(http);
    }
    else if (choice == "6")
    {
        await PublishCategoryWithReferenceAsync(http);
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

static async Task SubmitQuestionAsync(HttpClient httpClient)
{
    try
    {
        Console.Write("Введіть ваш Telegram ID (ціле число): ");
        if (!long.TryParse(Console.ReadLine(), out var studentTelegramId))
        {
            Console.WriteLine("Помилка: Telegram ID має бути цілим числом.");
            return;
        }

        Console.Write("Введіть текст запитання адміністратору: ");
        var text = Console.ReadLine() ?? string.Empty;

        var payload = new CreateQuestionRequestDto(studentTelegramId, text);
        var response = await httpClient.PostAsJsonAsync("/api/questions", payload);
        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        if (response.IsSuccessStatusCode)
        {
            var created = await response.Content.ReadFromJsonAsync<QuestionDto>(jsonOptions);
            Console.WriteLine("\nЗапитання успішно надіслано адміністратору:");
            Console.WriteLine($"  ID:         {created?.Id}");
            Console.WriteLine($"  TelegramID: {created?.StudentTelegramId}");
            Console.WriteLine($"  Текст:      {created?.Text}");
            Console.WriteLine($"  Створено:   {created?.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
        }
        else
        {
            var error = await response.Content.ReadFromJsonAsync<ApiErrorDto>(jsonOptions);
            Console.WriteLine($"\n[Відмова {(int)response.StatusCode}] {error?.Code}: {error?.Message}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

static async Task ShowQuestionsAsync(HttpClient httpClient)
{
    try
    {
        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var questions = await httpClient.GetFromJsonAsync<List<QuestionDto>>("/api/questions", jsonOptions) ?? [];

        Console.WriteLine($"\nНадісланих запитань у пам'яті сервера: {questions.Count}");
        Console.WriteLine(new string('-', 50));

        if (questions.Count == 0)
        {
            Console.WriteLine("Список запитань наразі порожній.");
            return;
        }

        foreach (var q in questions)
        {
            Console.WriteLine($"#{q.Id} | StudentTelegramId: {q.StudentTelegramId} | {q.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
            Console.WriteLine($"Текст: {q.Text}");
            Console.WriteLine(new string('-', 50));
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

static async Task ShowStudentQuestionsAsync(HttpClient httpClient)
{
    try
    {
        Console.Write("Введіть ваш Telegram ID (ціле число): ");
        if (!long.TryParse(Console.ReadLine(), out var studentTelegramId))
        {
            Console.WriteLine("Помилка: Telegram ID має бути цілим числом.");
            return;
        }

        var response = await httpClient.GetAsync($"/api/students/{studentTelegramId}/questions");
        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        if (response.IsSuccessStatusCode)
        {
            var questions = await response.Content.ReadFromJsonAsync<List<QuestionDto>>(jsonOptions) ?? [];
            Console.WriteLine($"\nЗнайдено запитань для студента {studentTelegramId}: {questions.Count}");
            Console.WriteLine(new string('-', 50));

            if (questions.Count == 0)
            {
                Console.WriteLine("Для цього Telegram ID запитань ще немає.");
                return;
            }

            foreach (var q in questions)
            {
                Console.WriteLine($"#{q.Id} | {q.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
                Console.WriteLine($"Текст: {q.Text}");
                Console.WriteLine(new string('-', 50));
            }
        }
        else
        {
            var error = await response.Content.ReadFromJsonAsync<ApiErrorDto>(jsonOptions);
            Console.WriteLine($"\n[Помилка {(int)response.StatusCode}] {error?.Code}: {error?.Message}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

static async Task PublishCategoryWithReferenceAsync(HttpClient httpClient)
{
    try
    {
        Console.Write("Введіть ваш Telegram ID (ціле число): ");
        if (!long.TryParse(Console.ReadLine(), out var authorTelegramId) || authorTelegramId <= 0)
        {
            Console.WriteLine("Помилка: Telegram ID має бути додатним цілим числом.");
            return;
        }

        Console.Write("Введіть назву нової категорії (мін. 3 символи): ");
        var categoryTitle = Console.ReadLine() ?? string.Empty;

        Console.Write("Введіть заголовок довідкового запису: ");
        var referenceTitle = Console.ReadLine() ?? string.Empty;

        Console.Write("Введіть текст довідки (від 15 символів — без попередження): ");
        var content = Console.ReadLine() ?? string.Empty;

        var payload = new PublishCategoryRequestDto(
            categoryTitle,
            referenceTitle,
            content,
            authorTelegramId);

        var response = await httpClient.PostAsJsonAsync("/api/categories/publish", payload);
        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<PublishCategoryResultDto>(jsonOptions);
            Console.WriteLine();
            if (result?.Message.StartsWith("Збережено з попередженням", StringComparison.OrdinalIgnoreCase) == true)
            {
                Console.WriteLine($"[ПОПЕРЕДЖЕННЯ] {result.Message}");
            }
            else
            {
                Console.WriteLine($"[УСПІХ] {result?.Message}");
            }
            Console.WriteLine($"  CategoryId:      {result?.CategoryId}");
            Console.WriteLine($"  ReferenceInfoId: {result?.ReferenceInfoId}");
        }
        else
        {
            var error = await response.Content.ReadFromJsonAsync<ApiErrorDto>(jsonOptions);
            Console.WriteLine($"\n[ВІДМОВА {(int)response.StatusCode}] {error?.Message ?? "Операцію відхилено."}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

record CategoryDto(int Id, string Title);
record ReferenceInfoDto(int Id, int CategoryId, string Title, string Content, string SourceUrl, string Keywords, DateTime UpdatedAt);
record CreateQuestionRequestDto(long StudentTelegramId, string Text);
record QuestionDto(int Id, long StudentTelegramId, string Text, DateTime CreatedAt);
record ApiErrorDto(string Code, string Message);
record PublishCategoryRequestDto(string CategoryTitle, string ReferenceTitle, string Content, long AuthorTelegramId);
record PublishCategoryResultDto(bool IsSuccess, string Message, int? CategoryId, int? ReferenceInfoId);