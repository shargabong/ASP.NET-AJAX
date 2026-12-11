# ASP.NET AJAX

Практические работы по разработке веб-приложений на ASP.NET Core: Razor Views, REST API, SignalR, слоистая архитектура и безопасность.

Автор: Гущин Даниил, группа 9/4-РПО-23/1

Все проекты на .NET 8, запускаются командой `dotnet run` из папки проекта.

## Разделы

| Раздел | Задание | Проект |
|--------|---------|--------|
| [Razor Views и клиентская часть](4_kurs/Razrabotka_veb_prilozheniy_ASP.NET_AJAX/Razor_Views_i_klientskaya_chast) | ТЗ1, ТЗ2, ТЗ3 | DashboardAdmin, TaskBoard |
| [REST API в ASP.NET Core](4_kurs/Razrabotka_veb_prilozheniy_ASP.NET_AJAX/Rest_API_v_ASP.NET_Core) | ТЗ | TaskFlowApi |
| [SignalR и real-time](4_kurs/Razrabotka_veb_prilozheniy_ASP.NET_AJAX/SignalR_i_real-time) | ТЗ | LiveMonitor |
| [Архитектура ASP.NET Core](4_kurs/Razrabotka_veb_prilozheniy_ASP.NET_AJAX/Arhitektura_ASP.Net_Core) | ТЗ | TaskBoard |
| [Безопасность: аутентификация и авторизация](4_kurs/Razrabotka_veb_prilozheniy_ASP.NET_AJAX/Bezopasnost) | ТЗ | TodoSecure, securityapp |
| [Панель дежурного (Dispatcher)](4_kurs/Razrabotka_veb_prilozheniy_ASP.NET_AJAX/Dispatcher) | итоговая | Dispatcher |

В каждой папке с заданием лежит pdf с текстом работы, рядом папка `proekt` с исходниками.

## Структура

```
4_kurs/
  Razrabotka_veb_prilozheniy_ASP.NET_AJAX/
    Razor_Views_i_klientskaya_chast/
      TZ1/  Практическая работа - Razor DashboardAdmin.pdf  proekt/
      TZ2/  Практическая работа - CSS Bootstrap Витрина товаров.pdf  proekt/
      TZ3/  Практическая работа - AJAX каталог.pdf  proekt/
    Rest_API_v_ASP.NET_Core/
      TZ/  Практическая работа - TaskFlow API.pdf  proekt/
    SignalR_i_real-time/
      TZ/  Практическая работа - LiveMonitor.pdf  proekt/
    Arhitektura_ASP.Net_Core/
      TZ/  Практическая работа - TaskBoard.pdf  proekt/
    Bezopasnost/
      TZ/  Практическая работа - SecureTodo.pdf  proekt/  proekt_2/
    Dispatcher/
      итоговое приложение: Razor Pages, AJAX, REST API, SignalR, Identity
```

В репозитории нет `bin`, `obj`, `.vs`, локальных баз и `wwwroot/lib`, их восстанавливает сам NuGet и шаблон проекта.

## Как запускать

```bash
cd 4_kurs/Razrabotka_veb_prilozheniy_ASP.NET_AJAX/Razor_Views_i_klientskaya_chast/TZ1/proekt
dotnet run
```

Порт смотрится в выводе консоли или в `Properties/launchSettings.json`. Для проектов с Entity Framework при первом запуске создаётся локальная SQLite база, миграции уже лежат в папке `Migrations`.
