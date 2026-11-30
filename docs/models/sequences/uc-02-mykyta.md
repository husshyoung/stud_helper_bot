# Діаграма послідовності — UC-02: Пошук контактів за ключовим словом

```mermaid
sequenceDiagram
    actor Student as Студент
    participant Client as stud_helper_bot.Client
    participant Api as stud_helper_bot.Api (GET /api/contacts)
    participant Service as ContactSearchService
    participant Store as BotMemoryStore

    Student->>Client: Обирає пошук і вводить ключове слово (keyword)
    Client->>Api: GET /api/contacts?keyword={text}
    Api->>Service: Search(keyword)

    alt keyword порожній або коротший за 2 символи
        Service-->>Api: 400 BadRequest (invalid_keyword)
        Api-->>Client: HTTP 400 + ApiError
        Client-->>Student: Виводить повідомлення про некоректний запит
    else keyword коректний
        Service->>Store: lock (SyncRoot) -> читання ReferenceInfos
        Store-->>Service: Список знайдених записів (без урахування регістру)

        alt Нічого не знайдено
            Service-->>Api: 404 NotFound (contacts_not_found)
            Api-->>Client: HTTP 404 + ApiError
            Client-->>Student: Виводить повідомлення «Контактів не знайдено»
        else Знайдено 1 або більше записів
            Service-->>Api: 200 OK + List<ReferenceInfo>
            Api-->>Client: HTTP 200 + JSON-масив контактів
            Client-->>Student: Відображає знайдені контакти, джерело та дату оновлення
        end
    end