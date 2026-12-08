# Діаграма послідовності: публікація категорії з довідковим записом (Спринт S2)

Діаграма відображає взаємодію компонентів під час створення нової категорії разом із першим довідковим записом (`POST /api/categories/publish`): перевірку предметного правила у `CategoryPublishingRule`, перевірку унікальності категорії та атомарне збереження обох сутностей у SQLite через `AppDbContext.SaveChangesAsync`.

```mermaid
sequenceDiagram
    actor U as Користувач (Client)
    participant API as HTTP-обробник (Program.cs)
    participant SVC as CategoryPublishingService
    participant RULE as CategoryPublishingRule
    participant DB as AppDbContext (SQLite)

    U->>API: POST /api/categories/publish (CategoryTitle, ReferenceTitle, Content, AuthorTelegramId)
    API->>SVC: CreateCategoryWithReferenceAsync(...)
    SVC->>RULE: Validate(categoryTitle, referenceTitle, content)

    alt Порушення правила (RuleOutcome.Rejected)
        RULE-->>SVC: RuleCheckResult(Rejected, Message)
        SVC-->>API: PublishCategoryResult(IsSuccess: false, Message)
        API-->>U: 400 Bad Request (ApiError)
    else Правило пройдено (Allowed або Warning)
        RULE-->>SVC: RuleCheckResult(Allowed / Warning, Message?)
        SVC->>DB: AnyAsync(перевірка дубліката назви категорії)
        alt Категорія вже існує
            DB-->>SVC: true
            SVC-->>API: PublishCategoryResult(IsSuccess: false, Message)
            API-->>U: 400 Bad Request (ApiError)
        else Нова категорія
            DB-->>SVC: false
            SVC->>DB: Add(Category), Add(ReferenceInfo), SaveChangesAsync()
            DB-->>SVC: Атомарно збережено обидва записи (CategoryId, ReferenceInfoId)
            SVC-->>API: PublishCategoryResult(IsSuccess: true, Message, CategoryId, ReferenceInfoId)
            API-->>U: 201 Created (PublishCategoryResult)
        end
    end