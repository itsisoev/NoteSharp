# NoteSharp

NoteSharp — HTTP API для заметок. Можно создавать, редактировать и удалять заметки, искать по заголовку и тексту и получать результаты постранично. Задачи и уровни пока [в планах](#что-дальше).

## Технологии

| Технология | Для чего используется |
| --- | --- |
| <img src="https://skillicons.dev/icons?i=cs" width="36" height="36" align="center" alt=""> **C#** | Язык проекта |
| <img src="https://skillicons.dev/icons?i=dotnet" width="36" height="36" align="center" alt=""> **.NET 11 и ASP.NET Core 11** | HTTP API на контроллерах и кэширование ответов через Output Caching |
| <img src="docs/icons/ef.svg" width="36" height="36" align="center" alt=""> **Entity Framework Core 10 и Npgsql 10** | Запросы к PostgreSQL и миграции схемы |
| <img src="https://skillicons.dev/icons?i=postgres" width="36" height="36" align="center" alt=""> **PostgreSQL 17** | Хранение заметок и полнотекстовый поиск с GIN-индексом |
| <img src="https://skillicons.dev/icons?i=redis" width="36" height="36" align="center" alt=""> **Redis 7 и StackExchange.Redis** | Кэш страниц заметок и сброс по тегу |
| <img src="https://skillicons.dev/icons?i=docker" width="36" height="36" align="center" alt=""> **Docker Compose** | Локальный запуск PostgreSQL и Redis |
| <img src="docs/icons/swagger.svg" width="36" height="36" align="center" alt=""> **Swagger UI (Swashbuckle)** | Просмотр и проверка запросов в браузере |

## Локальный запуск

Понадобятся .NET SDK 11, Docker Compose и инструмент `dotnet ef`. Из корня проекта запустите PostgreSQL и Redis.

```bash
docker compose up -d --wait postgres redis
docker compose exec redis redis-cli ping
docker compose exec postgres pg_isready -U notes_user -d notes_db
```

Проверьте, что `ConnectionStrings__DefaultConnection` указывает на нужную базу. Для локального контейнера из [docker-compose.yml](docker-compose.yml) подойдёт такая настройка в zsh или bash.

```bash
export ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=5432;Database=notes_db;Username=notes_user;Password=notes'
dotnet build
dotnet ef database update --project Notes.Infrastructure --startup-project Notes.Api
dotnet run --project Notes.Api --launch-profile http
```

Профиль `http` запускает API в режиме Development на порту 5052. В этом режиме доступны [Swagger UI](http://localhost:5052/swagger) и [спецификация OpenAPI](http://localhost:5052/openapi/v1.json).

Во втором терминале проверьте, что API возвращает список заметок.

```bash
curl -i 'http://localhost:5052/api/notes?page=1&pageSize=10'
```

**Для существующей базы** перед обновлением сделайте резервную копию. Миграция `EnsureNotesSchema` создаёт таблицу, поисковый столбец и индексы, если они отсутствуют. Автоматический откат этой миграции отключён, поскольку часть объектов могла существовать до обновления.

## Кэш Redis

В режиме Development API подключается к Redis на `127.0.0.1:6379`. Команда `redis-cli ping` должна вернуть `PONG`. Для другого адреса задайте `ConnectionStrings__Redis`. В [Program.cs](Notes.Api/Program.cs) Redis зарегистрирован безусловно. Автоматического переключения на кэш в памяти нет.

API кэширует успешные ответы `GET /api/notes` **на один час** (3600 секунд). У разных комбинаций `page`, `pageSize` и `search` отдельные записи. Повторите запрос выше и проверьте заголовок `Age` в ответе из кэша.

После сохранения изменений в PostgreSQL контроллер вызывает [CacheInvalidator](Notes.Api/Common/Caching/CacheInvalidator.cs), чтобы сбросить все страницы по тегу `notes`. Если при сбросе возникнет исключение, запрос может завершиться ошибкой, хотя изменения уже сохранены. Перед повторным созданием заметки проверьте, появилась ли она в базе.

## API заметок

| Метод и путь | Действие | Ответ при успехе |
| --- | --- | --- |
| `GET /api/notes` | Получить страницу заметок | 200 |
| `POST /api/notes` | Создать заметку | 201 |
| `PUT /api/notes/{id}` | Заменить заголовок и текст | 200 |
| `DELETE /api/notes/{id}` | Удалить заметку безвозвратно | 200 |

Для POST и PUT отправьте JSON с полями `title` и `content`. Сервер задаёт идентификатор и даты. Если заметки с указанным GUID нет, PUT и DELETE возвращают 404.

```json
{
  "title": "План на неделю",
  "content": "Заказать книги"
}
```

При `PUT` передавайте оба поля. Если пропустить одно из них, его значение заменится пустой строкой.

### Формат ответа

Пример ответа `GET /api/notes`, когда заметок ещё нет.

```json
{
  "data": { "items": [], "page": 1, "pageSize": 10, "hasNextPage": false },
  "statusCode": 200,
  "code": "NOTES_RETRIEVED",
  "message": "SUCCESS"
}
```

При успешных POST и PUT в `data` приходит заметка с полями `id`, `title`, `content`, `createdAt` и `updatedAt`. После удаления `data` равно `null`. Если параметры страницы выходят за допустимые границы, API возвращает HTTP 400 с описанием ошибок в `ValidationProblemDetails`.

### Поиск и пагинация

```http
GET /api/notes?page=1&pageSize=10&search=книги
```

Все параметры необязательны. Без параметров API возвращает до десяти самых новых заметок.

| Параметр | По умолчанию | Ограничение |
| --- | --- | --- |
| `page` | 1 | От 1 до 1 000 000 |
| `pageSize` | 10 | От 1 до 100 |
| `search` | Без фильтра | До 200 символов |

Поиск учитывает все введённые слова в заголовке и тексте без учёта регистра. Например, «книги» найдёт «Книги», но не «книга». PostgreSQL использует конфигурацию `simple`. Для поиска создан GIN-индекс по `SearchVector`.

Заметки отсортированы по `CreatedAt` и затем по `Id` по убыванию. В ответе `data.items` содержит заметки, а `data.hasNextPage` показывает, доступна ли следующая страница. Сервис запрашивает одну дополнительную запись и обходится без подсчёта всех совпадений.

## Архитектура

- **Notes.Api** принимает HTTP-запросы. [NotesController](Notes.Api/Controllers/NotesController.cs) проверяет параметры через атрибуты ASP.NET Core и формирует `ApiResponse<T>`. [Program.cs](Notes.Api/Program.cs) регистрирует зависимости.
- **Notes.Application** содержит [DTO](Notes.Application/DTOs/Notes), [INoteService](Notes.Application/Interfaces/INoteService.cs) и [NoteService](Notes.Application/Services/NoteService.cs). Сервис управляет операциями с заметками и пагинацией. Для доступа к данным он использует [IAppDbContext](Notes.Application/Interfaces/IAppDbContext.cs).
- **Notes.Core** определяет сущность [Note](Notes.Core/Entities/Note.cs).
- **Notes.Infrastructure** реализует [AppDbContext](Notes.Infrastructure/Data/AppDbContext.cs) через EF Core. Здесь находятся запросы PostgreSQL, [настройки индексов](Notes.Infrastructure/Data/Configurations/NoteConfiguration.cs) и [миграции](Notes.Infrastructure/Migrations).

## Что дальше

- **Задачи.** Добавим список дел с возможностью отмечать задачи выполненными.
- **Корзина.** Удалённые заметки и задачи можно будет восстановить или удалить навсегда.
- **Уровни.** За выполнение задач пользователь получит опыт. На первом уровне можно будет держать до трёх активных задач, а каждый новый уровень добавит ещё одно место. Завершённые задачи сразу освободят место.
- **Ежедневные испытания.** Каждый день появится небольшая цель с бонусным опытом. Например, завершить задачу, которая больше недели ждёт своего часа.
