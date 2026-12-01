New-Item -ItemType Directory -Force -Path "docs\models\sequences" | Out-Null

@'
# Sequence Diagram — UC-01: Отримання довідкової інформації

```mermaid
sequenceDiagram
    actor Student as Студент (Client)
    participant Api as stud_helper_bot.Api
    participant Service as ReferenceService
    participant Store as BotMemoryStore

    Student->>Api: GET /api/categories/{categoryId}/info
    Api->>Service: GetCategoryInfo(categoryId)

    alt categoryId <= 0
        Service-->>Api: Error (400 invalid_category_id)
        Api-->>Student: 400 BadRequest (ApiError)
    else categoryId > 0
        Service->>Store: lock(SyncRoot) та пошук Category і ReferenceInfos
        alt Категорію або довідку не знайдено
            Store-->>Service: порожній результат
            Service-->>Api: Error (404 category_not_found)
            Api-->>Student: 404 NotFound (ApiError)
        else Дані знайдено
            Store-->>Service: List<ReferenceInfo>
            Service-->>Api: 200 OK (List<ReferenceInfo>)
            Api-->>Student: 200 OK + Content, SourceUrl, UpdatedAt
        end
    end