# Діаграма послідовності: UC-03 «Запитання адміністратору»

Діаграма відображає взаємодію компонентів під час створення нового запитання (`POST /api/questions`) та перегляду списку запитань із пам'яті (`GET /api/questions`), включно з валідацією вхідних даних, перевіркою дубліката під `lock (store.SyncRoot)` та незмінністю стану `BotMemoryStore.Questions` у разі відмови.

```mermaid
sequenceDiagram
    actor S as Студент (Client)
    participant API as Web API (Program.cs)
    participant QS as QuestionService
    participant Store as BotMemoryStore

    S->>API: POST /api/questions (StudentTelegramId, Text)
    API->>QS: Create(request)
    QS->>QS: Перевірка StudentTelegramId > 0 та довжини Text (5..500)

    alt Невалідні дані
        QS-->>API: QuestionResult(Success: false, 400, invalid_student_id / invalid_question_text)
        API-->>S: 400 Bad Request (ApiError)
    else Дані коректні
        QS->>Store: lock (SyncRoot) — пошук дубліката за StudentTelegramId і Text
        alt Запитання вже існує для цього студента
            Store-->>QS: Дублікат знайдено (колекція не змінюється)
            QS-->>API: QuestionResult(Success: false, 409, duplicate_question)
            API-->>S: 409 Conflict (ApiError)
        else Нове запитання
            QS->>Store: Додати Question у Questions (під lock SyncRoot)
            Store-->>QS: Запис збережено в оперативній пам'яті
            QS-->>API: QuestionResult(Success: true, 201, Question)
            API-->>S: 201 Created (Question)
        end
    end

    Note over S,Store: Перегляд запитань у пам'яті: GET /api/questions -> QuestionService.GetAll() -> lock (SyncRoot) -> копія списку Questions
```
