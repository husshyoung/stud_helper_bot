using System.Collections.Concurrent;
using System.Text;
using Microsoft.Extensions.Configuration;
using stud_helper_bot.Client.Models;
using stud_helper_bot.Client.Services;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

Console.OutputEncoding = Encoding.UTF8;

var config = new ConfigurationBuilder()
    .AddEnvironmentVariables()
    .AddUserSecrets(typeof(Program).Assembly, optional: true)
    .Build();

var botToken = config["Telegram:Token"];
if (string.IsNullOrWhiteSpace(botToken))
{
  Console.WriteLine("Помилка: не знайдено Telegram:Token у user-secrets або змінних середовища.");
  return;
}

var apiBaseUrl = config["Api:BaseUrl"] ?? "http://localhost:5099";
using var http = new HttpClient { BaseAddress = new Uri(apiBaseUrl) };
IStudHelperApiFacade api = new StudHelperApiFacade(http);

var bot = new TelegramBotClient(botToken);
var sessions = new ConcurrentDictionary<long, UserSession>();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
  e.Cancel = true;
  cts.Cancel();
};

var me = await bot.GetMeAsync(cts.Token);
Console.WriteLine($"Бот @{me.Username} запущений! Підключено до API: {apiBaseUrl}");
Console.WriteLine("Натисніть Ctrl+C для зупинки.");

var receiverOptions = new ReceiverOptions
{
  AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery]
};

bot.StartReceiving(
    updateHandler: (client, update, ct) => HandleUpdateAsync(client, update, api, sessions, ct),
    pollingErrorHandler: HandlePollingErrorAsync,
    receiverOptions: receiverOptions,
    cancellationToken: cts.Token);

try
{
  await Task.Delay(Timeout.Infinite, cts.Token);
}
catch (OperationCanceledException)
{
  Console.WriteLine("Роботу бота завершено.");
}

static ReplyKeyboardMarkup BuildMainMenu() =>
    new(
    [
        [new KeyboardButton("📚 Категорії довідки"), new KeyboardButton("🔍 Пошук контактів")],
        [new KeyboardButton("❓ Задати запитання"), new KeyboardButton("📋 Мої запитання")],
        [new KeyboardButton("➕ Додати категорію"), new KeyboardButton("🗂 Усі запитання")]
    ])
    {
      ResizeKeyboard = true
    };

static ReplyKeyboardMarkup BuildCancelKeyboard() =>
    new([[new KeyboardButton("❌ Скасувати")]])
    {
      ResizeKeyboard = true
    };

static async Task HandleUpdateAsync(
    ITelegramBotClient bot,
    Update update,
    IStudHelperApiFacade api,
    ConcurrentDictionary<long, UserSession> sessions,
    CancellationToken ct)
{
  if (update.CallbackQuery is { } callback)
  {
    await HandleCallbackAsync(bot, callback, api, ct);
    return;
  }

  if (update.Message is not { Text: { } text, From: { } from })
    return;

  var chatId = update.Message.Chat.Id;
  var userId = from.Id;
  var trimmed = text.Trim();

  if (trimmed is "/start" or "/menu" or "❌ Скасувати")
  {
    sessions.TryRemove(userId, out _);
    await bot.SendTextMessageAsync(
        chatId,
        $"Вітаю, {from.FirstName}! Це stud_helper_bot.\nВаш Telegram ID: {userId}\n\nОберіть потрібну дію в меню нижче:",
        replyMarkup: BuildMainMenu(),
        cancellationToken: ct);
    return;
  }

  if (trimmed == "📚 Категорії довідки")
  {
    sessions.TryRemove(userId, out _);
    await SendCategoriesListAsync(bot, chatId, api, ct);
    return;
  }

  if (trimmed == "🔍 Пошук контактів")
  {
    sessions[userId] = new UserSession(DialogStep.AwaitingContactKeyword);
    await bot.SendTextMessageAsync(
        chatId,
        "Введіть ключове слово для пошуку (наприклад: гуртожиток, деканат, комендант, оплата):",
        replyMarkup: BuildCancelKeyboard(),
        cancellationToken: ct);
    return;
  }

  if (trimmed == "❓ Задати запитання")
  {
    sessions[userId] = new UserSession(DialogStep.AwaitingQuestionText);
    await bot.SendTextMessageAsync(
        chatId,
        "Напишіть текст вашого запитання адміністратору:",
        replyMarkup: BuildCancelKeyboard(),
        cancellationToken: ct);
    return;
  }

  if (trimmed == "📋 Мої запитання")
  {
    sessions.TryRemove(userId, out _);
    await SendStudentQuestionsAsync(bot, chatId, userId, api, ct);
    return;
  }

  if (trimmed == "🗂 Усі запитання")
  {
    sessions.TryRemove(userId, out _);
    await SendAllQuestionsAsync(bot, chatId, api, ct);
    return;
  }

  if (trimmed == "➕ Додати категорію")
  {
    sessions[userId] = new UserSession(DialogStep.AwaitingNewCategoryTitle);
    await bot.SendTextMessageAsync(
        chatId,
        "Крок 1/3. Введіть назву нової категорії (мінімум 3 символи):",
        replyMarkup: BuildCancelKeyboard(),
        cancellationToken: ct);
    return;
  }

  if (sessions.TryGetValue(userId, out var session))
  {
    await HandleDialogStepAsync(bot, chatId, userId, trimmed, session, api, sessions, ct);
    return;
  }

  await bot.SendTextMessageAsync(
      chatId,
      "Оберіть команду за допомогою кнопок меню або натисніть /start.",
      replyMarkup: BuildMainMenu(),
      cancellationToken: ct);
}

static async Task HandleDialogStepAsync(
    ITelegramBotClient bot,
    long chatId,
    long userId,
    string input,
    UserSession session,
    IStudHelperApiFacade api,
    ConcurrentDictionary<long, UserSession> sessions,
    CancellationToken ct)
{
  try
  {
    switch (session.Step)
    {
      case DialogStep.AwaitingContactKeyword:
        {
          sessions.TryRemove(userId, out _);
          var response = await api.SearchContactsAsync(input, ct);
          if (!response.IsSuccess)
          {
            await bot.SendTextMessageAsync(
                chatId,
                $"Помилка пошуку ({response.StatusCode}): {response.Error?.Message ?? "Невідома помилка"}",
                replyMarkup: BuildMainMenu(),
                cancellationToken: ct);
            return;
          }

          var items = response.Data ?? [];
          if (items.Count == 0)
          {
            await bot.SendTextMessageAsync(
                chatId,
                $"За запитом «{input}» нічого не знайдено.",
                replyMarkup: BuildMainMenu(),
                cancellationToken: ct);
            return;
          }

          var sb = new StringBuilder();
          sb.AppendLine($"Знайдено записів: {items.Count}\n");
          foreach (var item in items)
          {
            sb.AppendLine($"• {item.Title}");
            sb.AppendLine($"{item.Content}");
            if (!string.IsNullOrWhiteSpace(item.SourceUrl))
              sb.AppendLine($"Джерело: {item.SourceUrl}");
            sb.AppendLine();
          }

          await SendChunkedAsync(bot, chatId, sb.ToString(), BuildMainMenu(), ct);
          break;
        }

      case DialogStep.AwaitingQuestionText:
        {
          sessions.TryRemove(userId, out _);
          var response = await api.CreateQuestionAsync(new CreateQuestionRequestDto(userId, input), ct);
          if (response.IsSuccess && response.Data is { } created)
          {
            await bot.SendTextMessageAsync(
                chatId,
                $"Запитання #{created.Id} успішно надіслано!\n\nТекст: {created.Text}\nЧас: {created.CreatedAt:yyyy-MM-dd HH:mm} UTC",
                replyMarkup: BuildMainMenu(),
                cancellationToken: ct);
          }
          else
          {
            await bot.SendTextMessageAsync(
                chatId,
                $"Не вдалося надіслати запитання ({response.StatusCode}): {response.Error?.Message ?? "Помилка запиту"}",
                replyMarkup: BuildMainMenu(),
                cancellationToken: ct);
          }
          break;
        }

      case DialogStep.AwaitingNewCategoryTitle:
        {
          sessions[userId] = session with
          {
            Step = DialogStep.AwaitingNewReferenceTitle,
            CategoryTitle = input
          };
          await bot.SendTextMessageAsync(
              chatId,
              "Крок 2/3. Введіть заголовок довідкового запису:",
              replyMarkup: BuildCancelKeyboard(),
              cancellationToken: ct);
          break;
        }

      case DialogStep.AwaitingNewReferenceTitle:
        {
          sessions[userId] = session with
          {
            Step = DialogStep.AwaitingNewReferenceContent,
            ReferenceTitle = input
          };
          await bot.SendTextMessageAsync(
              chatId,
              "Крок 3/3. Введіть текст довідки (від 15 символів):",
              replyMarkup: BuildCancelKeyboard(),
              cancellationToken: ct);
          break;
        }

      case DialogStep.AwaitingNewReferenceContent:
        {
          sessions.TryRemove(userId, out _);
          var payload = new PublishCategoryRequestDto(
              session.CategoryTitle ?? string.Empty,
              session.ReferenceTitle ?? string.Empty,
              input,
              userId);

          var response = await api.PublishCategoryAsync(payload, ct);
          if (response.IsSuccess && response.Data is { } result)
          {
            await bot.SendTextMessageAsync(
                chatId,
                $"{result.Message}\nID категорії: {result.CategoryId}\nID запису: {result.ReferenceInfoId}",
                replyMarkup: BuildMainMenu(),
                cancellationToken: ct);
          }
          else
          {
            await bot.SendTextMessageAsync(
                chatId,
                $"Відмова ({response.StatusCode}): {response.Error?.Message ?? "Операцію відхилено"}",
                replyMarkup: BuildMainMenu(),
                cancellationToken: ct);
          }
          break;
        }
    }
  }
  catch (Exception ex)
  {
    sessions.TryRemove(userId, out _);
    await bot.SendTextMessageAsync(
        chatId,
        $"Помилка з'єднання з API ({ex.Message}). Перевірте, чи запущений stud_helper_bot.Api.",
        replyMarkup: BuildMainMenu(),
        cancellationToken: ct);
  }
}

static async Task SendCategoriesListAsync(
    ITelegramBotClient bot,
    long chatId,
    IStudHelperApiFacade api,
    CancellationToken ct)
{
  try
  {
    var response = await api.GetAllCategoriesAsync(ct);
    if (!response.IsSuccess)
    {
      await bot.SendTextMessageAsync(
          chatId,
          $"Не вдалося завантажити категорії ({response.StatusCode}): {response.Error?.Message}",
          replyMarkup: BuildMainMenu(),
          cancellationToken: ct);
      return;
    }

    var categories = response.Data ?? [];
    if (categories.Count == 0)
    {
      await bot.SendTextMessageAsync(
          chatId,
          "Список категорій наразі порожній.",
          replyMarkup: BuildMainMenu(),
          cancellationToken: ct);
      return;
    }

    var inlineKeyboard = new InlineKeyboardMarkup(
        categories.Select(c => new[] { InlineKeyboardButton.WithCallbackData(c.Title, $"cat:{c.Id}") }));

    await bot.SendTextMessageAsync(
        chatId,
        "Оберіть категорію довідника:",
        replyMarkup: inlineKeyboard,
        cancellationToken: ct);
  }
  catch (Exception ex)
  {
    await bot.SendTextMessageAsync(
        chatId,
        $"Помилка з'єднання з API: {ex.Message}",
        replyMarkup: BuildMainMenu(),
        cancellationToken: ct);
  }
}

static async Task HandleCallbackAsync(
    ITelegramBotClient bot,
    CallbackQuery callback,
    IStudHelperApiFacade api,
    CancellationToken ct)
{
  await bot.AnswerCallbackQueryAsync(callback.Id, cancellationToken: ct);

  if (callback.Message is null || callback.Data is null || !callback.Data.StartsWith("cat:"))
    return;

  if (!int.TryParse(callback.Data.AsSpan(4), out var categoryId))
    return;

  var chatId = callback.Message.Chat.Id;

  try
  {
    var response = await api.GetCategoryInfoAsync(categoryId, ct);
    if (!response.IsSuccess)
    {
      await bot.SendTextMessageAsync(
          chatId,
          $"Помилка ({response.StatusCode}): {response.Error?.Message}",
          cancellationToken: ct);
      return;
    }

    var items = response.Data ?? [];
    if (items.Count == 0)
    {
      await bot.SendTextMessageAsync(chatId, "У цій категорії ще немає записів.", cancellationToken: ct);
      return;
    }

    var sb = new StringBuilder();
    foreach (var item in items)
    {
      sb.AppendLine($"📌 {item.Title}");
      sb.AppendLine(item.Content);
      if (!string.IsNullOrWhiteSpace(item.SourceUrl))
        sb.AppendLine($"Джерело: {item.SourceUrl}");
      sb.AppendLine($"Оновлено: {item.UpdatedAt:dd.MM.yyyy HH:mm} UTC");
      sb.AppendLine("--------------------");
    }

    await SendChunkedAsync(bot, chatId, sb.ToString(), BuildMainMenu(), ct);
  }
  catch (Exception ex)
  {
    await bot.SendTextMessageAsync(chatId, $"Помилка з'єднання з API: {ex.Message}", cancellationToken: ct);
  }
}

static async Task SendStudentQuestionsAsync(
    ITelegramBotClient bot,
    long chatId,
    long userId,
    IStudHelperApiFacade api,
    CancellationToken ct)
{
  try
  {
    var response = await api.GetStudentQuestionsAsync(userId, ct);
    if (!response.IsSuccess)
    {
      await bot.SendTextMessageAsync(
          chatId,
          $"Помилка ({response.StatusCode}): {response.Error?.Message}",
          replyMarkup: BuildMainMenu(),
          cancellationToken: ct);
      return;
    }

    var questions = response.Data ?? [];
    if (questions.Count == 0)
    {
      await bot.SendTextMessageAsync(
          chatId,
          "Ви ще не надсилали запитань.",
          replyMarkup: BuildMainMenu(),
          cancellationToken: ct);
      return;
    }

    var sb = new StringBuilder();
    sb.AppendLine($"Ваші запитання ({questions.Count}):\n");
    foreach (var q in questions)
    {
      sb.AppendLine($"#{q.Id} ({q.CreatedAt:dd.MM.yyyy HH:mm} UTC)");
      sb.AppendLine(q.Text);
      sb.AppendLine();
    }

    await SendChunkedAsync(bot, chatId, sb.ToString(), BuildMainMenu(), ct);
  }
  catch (Exception ex)
  {
    await bot.SendTextMessageAsync(
        chatId,
        $"Помилка з'єднання з API: {ex.Message}",
        replyMarkup: BuildMainMenu(),
        cancellationToken: ct);
  }
}

static async Task SendAllQuestionsAsync(
    ITelegramBotClient bot,
    long chatId,
    IStudHelperApiFacade api,
    CancellationToken ct)
{
  try
  {
    var questions = await api.GetAllQuestionsAsync(ct);
    if (questions.Count == 0)
    {
      await bot.SendTextMessageAsync(
          chatId,
          "Список усіх запитань порожній.",
          replyMarkup: BuildMainMenu(),
          cancellationToken: ct);
      return;
    }

    var sb = new StringBuilder();
    sb.AppendLine($"Усього запитань у системі: {questions.Count}\n");
    foreach (var q in questions)
    {
      sb.AppendLine($"#{q.Id} | Студент: {q.StudentTelegramId} | {q.CreatedAt:dd.MM.yyyy HH:mm} UTC");
      sb.AppendLine(q.Text);
      sb.AppendLine();
    }

    await SendChunkedAsync(bot, chatId, sb.ToString(), BuildMainMenu(), ct);
  }
  catch (Exception ex)
  {
    await bot.SendTextMessageAsync(
        chatId,
        $"Помилка з'єднання з API: {ex.Message}",
        replyMarkup: BuildMainMenu(),
        cancellationToken: ct);
  }
}

static async Task SendChunkedAsync(
    ITelegramBotClient bot,
    long chatId,
    string text,
    IReplyMarkup? replyMarkup,
    CancellationToken ct)
{
  const int maxChunk = 3800;
  for (var i = 0; i < text.Length; i += maxChunk)
  {
    var chunk = text.Substring(i, Math.Min(maxChunk, text.Length - i));
    var isLast = i + maxChunk >= text.Length;
    await bot.SendTextMessageAsync(
        chatId,
        chunk,
        replyMarkup: isLast ? replyMarkup : null,
        cancellationToken: ct);
  }
}

static Task HandlePollingErrorAsync(ITelegramBotClient bot, Exception exception, CancellationToken ct)
{
  var message = exception switch
  {
    ApiRequestException apiEx => $"Telegram API Error [{apiEx.ErrorCode}]: {apiEx.Message}",
    _ => exception.ToString()
  };
  Console.WriteLine(message);
  return Task.CompletedTask;
}

enum DialogStep
{
  AwaitingContactKeyword,
  AwaitingQuestionText,
  AwaitingNewCategoryTitle,
  AwaitingNewReferenceTitle,
  AwaitingNewReferenceContent
}

sealed record UserSession(
    DialogStep Step,
    string? CategoryTitle = null,
    string? ReferenceTitle = null);
