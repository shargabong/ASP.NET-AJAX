# REST API в ASP.NET Core

Задание на проектирование REST API: контроллеры задач и проектов, модели-сущности, DTO, коды ответов и маршруты.

Методичка лежит в `TZ/`, исходники в `proekt/`.

## TaskFlow API

Web API на ASP.NET Core Controller-based подход, сущности `Project`, `TaskItem`, `AppUser`, контроллеры `ProjectController` и `TaskController`.

Запуск:

```bash
cd proekt
dotnet run
```

Смотреть: Swagger по адресу из консоли, запросы в `TaskFlowApi.http` можно отправлять прямо из Visual Studio или VS Code.

Примеры:

```http
GET /api/tasks
POST /api/tasks
```
