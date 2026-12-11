# Панель дежурного (Dispatcher)

Веб-приложение для мониторинга сервисов и разбора инцидентов. Дежурный видит, что
горит, меняет статусы, пишет комментарии, остальные узнают об этом сразу, без
перезагрузки. Снаружи то же самое доступно по REST API с JWT.

## Что умеет

- **Razor Pages**: дашборд, список инцидентов, карточка, создание и редактирование,
  сервисы, уведомления, профиль, админка.
- **AJAX**: комментарии, смена статуса, удаление (одного и нескольких), подгрузка
  новых комментариев. Запросы без перезагрузки страницы.
- **REST API**: `/api/v1` и `/api/v2` (CRUD), `/api/auth/login`, Swagger.
- **SignalR**: живые события в дашборде и карточке инцидента.
- **Безопасность**: вход через Identity, роли, права на чужой инцидент, CSRF, CSP.
- **Хранение**: EF Core + SQLite.

## Запуск

Нужен .NET 8 SDK.

```bash
cd 4_kurs/Razrabotka_veb_prilozheniy_ASP.NET_AJAX/Dispatcher
dotnet run
```

Откроется `http://localhost:5250`. База и тестовые данные создаются сами при первом запуске.

Если порт занят или нужен другой, например 5080:

```bash
dotnet run --urls http://localhost:5080
```

Swagger: `http://localhost:5250/swagger` (или тот порт, что указан выше).

## Вход

| Роль | E-mail | Пароль |
|------|--------|--------|
| Админ | `admin@example.com` | `Admin123` |
| Дежурный | `oncall@example.com` | `OnCall123` |

Новые пользователи при регистрации получают роль дежурного.

## Где смотреть

| Что | Где в приложении | Где в коде |
|-----|------------------|------------|
| Серверный рендер | `/Incidents` | `Pages/Incidents/` |
| Формы и валидация | `/Incidents/Create` | `Pages/Incidents/Create.cshtml.cs` |
| AJAX | карточка инцидента и список | `wwwroot/js/`, `Pages/Incidents/` |
| CSRF | любой POST без токена даёт 400 | `Infrastructure/CsrfFilter.cs` |
| REST API | `/swagger` | `Controllers/` |
| JWT | `POST /api/auth/login` | `Services/TokenService.cs` |
| Версии API | `/api/v1`, `/api/v2` | `Controllers/V1`, `Controllers/V2` |
| SignalR | дашборд, карточка инцидента | `Hubs/`, `Services/IncidentEventsService.cs` |
| Права на инцидент | чужой инцидент даёт 403 | `Authorization/IncidentOwnerHandler.cs` |
| CSP и заголовки | ответы браузеру | `Middleware/SecurityHeadersExtensions.cs` |

## Как проверить

1. Открыть `/Incidents` без входа, уйдёт на логин.
2. Зайти дежурным и открыть `/Admin/Users`, будет отказ.
3. Дежурному открыть чужой инцидент, будет 403.
4. AJAX без CSRF-токена, будет 400.
5. API без токена, 401. С токеном из `/api/auth/login`, 200.
6. Написать в комментарий `<script>alert(1)</script>`, покажется обычным текстом.

## API без Swagger

Файл `Dispatcher.http` открывается в Visual Studio или VS Code (расширение REST Client)
и выполняется прямо из IDE. В нём логин, токен и запросы по инцидентам.
