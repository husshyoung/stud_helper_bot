## Результат статичного аналізу

- Початковий коміт: `67cf69e0324b15b215624d41252c6f29025b1dd7`
- Проєкт і початковий аналіз: http://localhost:9000/dashboard?id=stud_helper_bot
- Версії сервера та сканера: SonarQube Community Build 26.12 (локальне розгортання `C:\sonarqube`), SonarScanner for .NET 12.1.0
- Профіль правил і область аналізу: Sonar way core (C#), Overall Code (`stud_helper_bot.slnx`)
- Правило та повідомлення: `csharpsquid:S6966 — Await RunAsync instead.`
- Розташування в коді: `src/stud_helper_bot.Api/Program.cs:108`
- Можлива проблема та її наслідок: синхронний виклик `app.Run()` блокує потік виконання замість асинхронного очікування завершення вебхоста через `await app.RunAsync()`, що знижує узгодженість асинхронної моделі ASP.NET Core
- Рішення та пов’язана задача: замінено `app.Run()` на `await app.RunAsync()` у гілці `fix/sonar-issue`; задача `#<НОМЕР_ISSUE>` (`SONAR-01`) на дошці Канбану
- Коміт після зміни: `eb0b1eb2e88674db2ca82af4d0adacb4d5350510`
- Повторний аналіз: http://localhost:9000/project/issues?id=stud_helper_bot&issueStatuses=FIXED
- Стан повідомлення та висновок: статус повідомлення змінено на `Fixed`, регресійні тести пройшли успішно (`total: 35; failed: 0`); критерій якості щодо статичного аналізу виконано
