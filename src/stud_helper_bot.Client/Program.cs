using System.Text;
using stud_helper_bot.Client.Models;
using stud_helper_bot.Client.Services;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5000") };
IStudHelperApiFacade api = new StudHelperApiFacade(http);

while (true)
{
    Console.WriteLine("\nstud_helper_bot (v1.0.0)");
    Console.WriteLine("1. Переглянути довідкову інформацію (UC-01)");
    Console.WriteLine("2. Пошук контактів за ключовим словом (UC-02)");
    Console.WriteLine("3. Надіслати запитання адміністратору (UC-03)");
    Console.WriteLine("4. Переглянути надіслані запитання (UC-03)");
    Console.WriteLine("5. Переглянути мої запитання за Telegram ID (S1)");
    Console.WriteLine("6. Створити категорію та довідковий запис (S2)");
    Console.WriteLine("7. Переглянути всі довідкові категорії (S3)");
    Console.WriteLine("0. Вихід");
    Console.Write("Оберіть дію: ");

    var choice = Console.ReadLine()?.Trim();
    if (choice == "0") break;

    if (choice == "1")
    {
        await ShowReferenceInfoAsync(api);
    }
    else if (choice == "2")
    {
        await SearchContactsAsync(api);
    }
    else if (choice == "3")
    {
        await SubmitQuestionAsync(api);
    }
    else if (choice == "4")
    {
        await ShowQuestionsAsync(api);
    }
    else if (choice == "5")
    {
        await ShowStudentQuestionsAsync(api);
    }
    else if (choice == "6")
    {
        await PublishCategoryWithReferenceAsync(api);
    }
    else if (choice == "7")
    {
        await ShowAllCategoriesAsync(api);
    }
    else
    {
        Console.WriteLine("Невідома команда. Спробуйте ще раз.");
    }
}

static async Task ShowReferenceInfoAsync(IStudHelperApiFacade api)
{
    try
    {
        var categories = await api.GetCategoriesAsync();
        if (categories.Count > 0)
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

        var response = await api.GetCategoryInfoAsync(categoryId);
        if (response.IsSuccess)
        {
            var items = response.Data ?? [];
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
            Console.WriteLine($"\nВідмова сервера ({response.StatusCode}): {response.Error?.Message ?? "Помилка запиту"}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

static async Task SearchContactsAsync(IStudHelperApiFacade api)
{
    try
    {
        Console.Write("Введіть ключове слово для пошуку (наприклад, деканат, комендант, оплата): ");
        var keyword = Console.ReadLine() ?? string.Empty;

        var response = await api.SearchContactsAsync(keyword);

        if (response.IsSuccess)
        {
            var contacts = response.Data;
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
            Console.WriteLine($"\n[Помилка {response.StatusCode}] {response.Error?.Code}: {response.Error?.Message}\n");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

static async Task SubmitQuestionAsync(IStudHelperApiFacade api)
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
        var response = await api.CreateQuestionAsync(payload);

        if (response.IsSuccess)
        {
            var created = response.Data;
            Console.WriteLine("\nЗапитання успішно надіслано адміністратору:");
            Console.WriteLine($"  ID:         {created?.Id}");
            Console.WriteLine($"  TelegramID: {created?.StudentTelegramId}");
            Console.WriteLine($"  Текст:      {created?.Text}");
            Console.WriteLine($"  Створено:   {created?.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
        }
        else
        {
            Console.WriteLine($"\n[Відмова {response.StatusCode}] {response.Error?.Code}: {response.Error?.Message}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

static async Task ShowQuestionsAsync(IStudHelperApiFacade api)
{
    try
    {
        var questions = await api.GetAllQuestionsAsync();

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

static async Task ShowStudentQuestionsAsync(IStudHelperApiFacade api)
{
    try
    {
        Console.Write("Введіть ваш Telegram ID (ціле число): ");
        if (!long.TryParse(Console.ReadLine(), out var studentTelegramId))
        {
            Console.WriteLine("Помилка: Telegram ID має бути цілим числом.");
            return;
        }

        var response = await api.GetStudentQuestionsAsync(studentTelegramId);

        if (response.IsSuccess)
        {
            var questions = response.Data ?? [];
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
            Console.WriteLine($"\n[Помилка {response.StatusCode}] {response.Error?.Code}: {response.Error?.Message}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

static async Task PublishCategoryWithReferenceAsync(IStudHelperApiFacade api)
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

        var response = await api.PublishCategoryAsync(payload);

        if (response.IsSuccess)
        {
            var result = response.Data;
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
            Console.WriteLine($"\n[ВІДМОВА {response.StatusCode}] {response.Error?.Message ?? "Операцію відхилено."}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}

static async Task ShowAllCategoriesAsync(IStudHelperApiFacade api)
{
    try
    {
        var response = await api.GetAllCategoriesAsync();

        if (response.IsSuccess)
        {
            var categories = response.Data ?? [];
            Console.WriteLine($"\nУсього категорій у довіднику: {categories.Count}");
            Console.WriteLine(new string('-', 50));

            if (categories.Count == 0)
            {
                Console.WriteLine("Список категорій порожній.");
                return;
            }

            foreach (var category in categories)
            {
                Console.WriteLine($"  #{category.Id} — {category.Title}");
            }
            Console.WriteLine(new string('-', 50));
        }
        else
        {
            Console.WriteLine($"\n[Помилка {response.StatusCode}] {response.Error?.Code ?? "API_ERROR"}: {response.Error?.Message ?? "Не вдалося отримати список категорій."}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nНе вдалося з'єднатися з сервером: {ex.Message}");
    }
}