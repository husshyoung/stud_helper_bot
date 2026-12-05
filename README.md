# Stud Helper Bot

Навчальний проєкт Telegram-бота для допомоги студентам (Лабораторна робота).

## Документація
- [👥 Склад команди та розподіл ролей](docs/team.md)

## Запуск проєкту
Щоб запустити API локально, виконайте команду:
`dotnet run --project src/stud_helper_bot.Api`

## База даних (SQLite + EF Core)

Проєкт використовує **SQLite** через **Entity Framework Core**. Файл бази даних (`stud_helper.db`) створюється автоматично в папці `src/stud_helper_bot.Api/Data/` і не додається до Git.

### Застосування міграцій вручну
Перед першим запуском (або після оновлення міграцій) виконайте з кореня репозиторію:
```bash
dotnet ef database update --project src/stud_helper_bot.Api