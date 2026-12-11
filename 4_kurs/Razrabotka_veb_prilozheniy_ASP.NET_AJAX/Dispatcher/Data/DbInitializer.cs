using Dispatcher.Data;
using Dispatcher.Infrastructure;
using Dispatcher.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Data;

// Тестовые данные при первом запуске
public static class DbInitializer
{
    private const string AdminEmail = "admin@example.com";
    private const string AdminPassword = "Admin123";
    private const string OnCallEmail = "oncall@example.com";
    private const string OnCallPassword = "OnCall123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        var context = sp.GetRequiredService<AppDbContext>();
        var userManager = sp.GetRequiredService<UserManager<AppUser>>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        foreach (var role in new[] { Authorization.AppRoles.Admin, Authorization.AppRoles.OnCall })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin == null)
        {
            admin = new AppUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                FullName = "Админ Системы",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(admin, AdminPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Не удалось создать seed-админа: " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
            await userManager.AddToRoleAsync(admin, Authorization.AppRoles.Admin);
        }

        var onCall = await userManager.FindByEmailAsync(OnCallEmail);
        if (onCall == null)
        {
            onCall = new AppUser
            {
                UserName = OnCallEmail,
                Email = OnCallEmail,
                FullName = "Иван Дежурный",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(onCall, OnCallPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Не удалось создать seed-дежурного: " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
            await userManager.AddToRoleAsync(onCall, Authorization.AppRoles.OnCall);
        }

        if (!await context.Services.AnyAsync())
        {
            context.Services.AddRange(
                new Service
                {
                    Name = "API Gateway",
                    Description = "Точка входа для всех внешних запросов",
                    OwnerId = admin.Id
                },
                new Service
                {
                    Name = "Auth Service",
                    Description = "Аутентификация и выдача токенов",
                    OwnerId = admin.Id
                },
                new Service
                {
                    Name = "Billing Worker",
                    Description = "Фоновое списание платежей",
                    OwnerId = onCall.Id
                },
                new Service
                {
                    Name = "Notification Hub",
                    Description = "Рассылка пушей и писем",
                    OwnerId = onCall.Id
                },
                new Service
                {
                    Name = "Search Indexer",
                    Description = "Переиндексация каталога",
                    OwnerId = admin.Id
                });
            await context.SaveChangesAsync();
        }

        if (!await context.Tags.AnyAsync())
        {
            context.Tags.AddRange(
                new Tag { Name = "network" },
                new Tag { Name = "database" },
                new Tag { Name = "timeout" },
                new Tag { Name = "deploy" });
            await context.SaveChangesAsync();
        }

        if (!await context.Incidents.AnyAsync())
        {
            var apiGateway = await context.Services.FirstAsync(s => s.Name == "API Gateway");
            var auth = await context.Services.FirstAsync(s => s.Name == "Auth Service");
            var billing = await context.Services.FirstAsync(s => s.Name == "Billing Worker");
            var hub = await context.Services.FirstAsync(s => s.Name == "Notification Hub");

            var tags = await context.Tags.ToDictionaryAsync(t => t.Name);
            var now = LocalTime.Now;

            var incidents = new List<Incident>
            {
                new()
                {
                    Title = "Рост 5xx на API Gateway",
                    Description = "Пользователи видят ошибку 502 на части запросов.",
                    Status = IncidentStatus.InProgress,
                    Priority = IncidentPriority.Critical,
                    ServiceId = apiGateway.Id,
                    CreatedById = admin.Id,
                    CreatedAt = now.AddHours(-3)
                },
                new()
                {
                    Title = "Медленная авторизация",
                    Description = "Login отвечает дольше 5 секунд в часы пик.",
                    Status = IncidentStatus.Open,
                    Priority = IncidentPriority.High,
                    ServiceId = auth.Id,
                    CreatedById = onCall.Id,
                    CreatedAt = now.AddHours(-2)
                },
                new()
                {
                    Title = "Не списались платежи",
                    Description = "Очередь billing застряла, воркер не забирает задачи.",
                    Status = IncidentStatus.Open,
                    Priority = IncidentPriority.Critical,
                    ServiceId = billing.Id,
                    CreatedById = onCall.Id,
                    CreatedAt = now.AddHours(-1)
                },
                new()
                {
                    Title = "Пропали пуши в мобилку",
                    Description = "Часть пользователей не получает уведомления.",
                    Status = IncidentStatus.Resolved,
                    Priority = IncidentPriority.Medium,
                    ServiceId = hub.Id,
                    CreatedById = onCall.Id,
                    CreatedAt = now.AddDays(-1),
                    ResolvedAt = now.AddHours(-5)
                },
                new()
                {
                    Title = "Ошибка конфигурации при деплое",
                    Description = "После релиза сервис поднялся со старым конфигом.",
                    Status = IncidentStatus.Closed,
                    Priority = IncidentPriority.Low,
                    ServiceId = apiGateway.Id,
                    CreatedById = admin.Id,
                    CreatedAt = now.AddDays(-2),
                    ResolvedAt = now.AddDays(-2)
                }
            };

            context.Incidents.AddRange(incidents);
            await context.SaveChangesAsync();

            context.IncidentComments.AddRange(
                new IncidentComment
                {
                    IncidentId = incidents[0].Id,
                    AuthorId = onCall.Id,
                    Content = "Посмотрел логи, падает один из апстримов. Смотрю дальше.",
                    CreatedAt = now.AddHours(-2.5)
                },
                new IncidentComment
                {
                    IncidentId = incidents[0].Id,
                    AuthorId = admin.Id,
                    Content = "Перекинул трафик на резервный узел, мониторим.",
                    CreatedAt = now.AddHours(-1)
                },
                new IncidentComment
                {
                    IncidentId = incidents[1].Id,
                    AuthorId = onCall.Id,
                    Content = "Подозрение на медленный запрос к базе сессий.",
                    CreatedAt = now.AddHours(-1.5)
                },
                new IncidentComment
                {
                    IncidentId = incidents[2].Id,
                    AuthorId = onCall.Id,
                    Content = "Рестартил воркер, очередь пошла.",
                    CreatedAt = now.AddMinutes(-40)
                });

            var first = incidents[0];
            var second = incidents[1];
            var third = incidents[2];
            context.IncidentTags.AddRange(
                new IncidentTag { IncidentId = first.Id, TagId = tags["network"].Id },
                new IncidentTag { IncidentId = first.Id, TagId = tags["deploy"].Id },
                new IncidentTag { IncidentId = second.Id, TagId = tags["database"].Id },
                new IncidentTag { IncidentId = second.Id, TagId = tags["timeout"].Id },
                new IncidentTag { IncidentId = third.Id, TagId = tags["timeout"].Id });

            context.Notifications.AddRange(
                new Notification
                {
                    UserId = onCall.Id,
                    IncidentId = first.Id,
                    Message = "Новый критичный инцидент: рост 5xx на API Gateway",
                    CreatedAt = now.AddHours(-3)
                },
                new Notification
                {
                    UserId = admin.Id,
                    IncidentId = third.Id,
                    Message = "Новый критичный инцидент: не списались платежи",
                    CreatedAt = now.AddHours(-1)
                });

            await context.SaveChangesAsync();
        }
    }
}
