# Dispatcher — панель дежурного

Веб-приложение для мониторинга сервисов и разбора инцидентов. Дежурный видит, что
горит, меняет статусы, пишет комментарии, а остальные участники узнают об этом
сразу — без перезагрузки страницы. Снаружи то же самое доступно по REST API с JWT.

## Что внутри

- **Razor Pages**: дашборд, список инцидентов, детальная, форма создания и редактирования,
  сервисы, уведомления, профиль, админка. Layout с навигацией, которая меняется от роли.
- **AJAX**: добавление комментария, смена статуса инцидента, удаление одного и
  нескольких инцидентов через модалку подтверждения, подгрузка только новых
  комментариев по `lastId`, отметка уведомления прочитанным. Токен в заголовке `X-CSRF-TOKEN`.
- **REST API**: `/api/v1/incidents` и `/api/v2/incidents` (полный CRUD), `/api/auth/login`,
  `/api/services`. JWT, DTO, ProblemDetails, Swagger с авторизацией по токену.
- **SignalR**: хаб `/hubs/incidents` с `[Authorize]`, группы `lobby` и `service:{id}`,
  автоматическое переподключение, отправка событий из `IHubContext` (страницы, API, фоновая задача).
- **EF Core**: SQLite, пять связанных таблиц плюс Identity, связь 1:M и M:N через
  `IncidentTags` с составным ключом, индексы, миграции, seed в коде.
- **Безопасность**: ASP.NET Core Identity, роли `Admin` и `OnCall`, custom-политика
  «владелец инцидента», resource-based авторизация через `IAuthorizationService`,
  CSRF для форм и AJAX (`Infrastructure/CsrfFilter.cs`), CSP и security headers.
- **Время**: в базе хранится UTC, пользователю показываем в местном поясе
  через единую точку `Infrastructure/LocalTime.cs`.

## Запуск

Нужен .NET 8 SDK.

```bash
dotnet restore
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef database update
dotnet run
```

Приложение стартует на адресе из `launchSettings.json` (`http://localhost:5250`).
Для защиты удобно поднять явно на 5080:

```bash
dotnet run --urls http://localhost:5080
```
База `dispatcher.db` создаётся миграциями, тестовые данные заливаются при первом запуске.

Swagger: `/swagger`.

## Тестовые аккаунты

| Роль | E-mail | Пароль |
|------|--------|--------|
| Админ | `admin@example.com` | `Admin123` |
| Дежурный | `oncall@example.com` | `OnCall123` |

Новые пользователи при регистрации получают роль `OnCall`.

## Где посмотреть каждую технологию

| Технология | Где смотреть |
|------------|--------------|
| Серверный рендер | `/Incidents` — данные из базы через `@model` |
| Формы с валидацией | `/Incidents/Create`, `/Services/Create` (POST, ModelState) |
| AJAX | Карточка инцидента: комментарий и смена статуса. Список: удаление и массовое удаление. Фильтр по сервису |
| CSRF в AJAX | `wwwroot/js/site.js`, заголовок `X-CSRF-TOKEN`; сервер — `Infrastructure/CsrfFilter.cs` |
| REST API | Swagger `/swagger`, `.http` файл `Dispatcher.http` |
| JWT | `POST /api/auth/login` -> токен, дальше `Authorization: Bearer` |
| Версии API | `/api/v1/incidents/1` и `/api/v2/incidents/1` (v2: `resolvedByName`, `recentComments`) |
| SignalR | Дашборд: журнал событий. Карточка инцидента: живые комментарии |
| Группы хабов | `lobby` и `service:{id}` в `Hubs/IncidentHub.cs` |
| IHubContext | `Services/IncidentEventsService.cs`, `Services/CriticalIncidentWatcher.cs` |
| Политика владельца | `Authorization/IncidentOwnerHandler.cs` |
| CSP и заголовки | `Middleware/SecurityHeadersExtensions.cs` |

## Модель данных

- `Services` 1:M `Incidents`
- `AppUser` 1:M `Incidents` (создатель), 1:M `IncidentComments`, 1:M `Notifications`
- `Incidents` 1:M `IncidentComments`
- `Incidents` M:N `Tags` через `IncidentTags` (составной ключ `IncidentId, TagId`)

Индексы: `Incidents.Status`, `Incidents.CreatedAt`, `Services.Name`, `Notifications(UserId, IsRead)`.

## Проверка безопасности

1. Открыть `/Incidents` без входа — уйдёт на `/Account/Login`.
2. Войти дежурным и открыть `/Admin/Users` — получит `/Account/AccessDenied`.
3. Дежурный открывает чужой инцидент — 403.
4. AJAX без `X-CSRF-TOKEN` — 400 с JSON-ошибкой.
5. API без токена — 401, с JWT — 200.
6. Текст `<script>alert(1)</script>` в комментарии выводится как текст, CSP блокирует инлайны.

## .http файл

`Dispatcher.http` содержит логин, получение токена и все запросы по инцидентам,
включая негативные сценарии (401, 400, 403). Открывается в Visual Studio или VS Code
(расширение REST Client) и выполняется из IDE.
