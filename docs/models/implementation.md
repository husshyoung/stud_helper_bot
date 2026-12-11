# Діаграма класів реалізації (Спринт S3 — Фасад клієнта API)

```mermaid
classDiagram
    class ClientProgram {
        +ShowReferenceInfoAsync(api)
        +SearchContactsAsync(api)
        +SubmitQuestionAsync(api)
        +ShowQuestionsAsync(api)
        +ShowStudentQuestionsAsync(api)
        +PublishCategoryWithReferenceAsync(api)
        +ShowAllCategoriesAsync(api)
    }

    class IStudHelperApiFacade {
        <<interface>>
        +GetCategoriesAsync()
        +GetAllCategoriesAsync()
        +GetCategoryInfoAsync(categoryId)
        +SearchContactsAsync(keyword)
        +CreateQuestionAsync(request)
        +GetAllQuestionsAsync()
        +GetStudentQuestionsAsync(studentTelegramId)
        +PublishCategoryAsync(request)
    }

    class StudHelperApiFacade {
        -HttpClient _httpClient
        +GetCategoriesAsync()
        +GetAllCategoriesAsync()
        +GetCategoryInfoAsync(categoryId)
        +SearchContactsAsync(keyword)
        +CreateQuestionAsync(request)
        +GetAllQuestionsAsync()
        +GetStudentQuestionsAsync(studentTelegramId)
        +PublishCategoryAsync(request)
    }

    class HttpClient

    ClientProgram ..> IStudHelperApiFacade : використовує
    StudHelperApiFacade ..|> IStudHelperApiFacade : реалізує
    StudHelperApiFacade ..> HttpClient : надсилає HTTP-запити
