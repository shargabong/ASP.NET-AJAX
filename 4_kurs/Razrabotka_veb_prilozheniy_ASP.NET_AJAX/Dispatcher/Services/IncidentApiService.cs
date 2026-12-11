using System.Security.Claims;
using Dispatcher.Authorization;
using Dispatcher.Data;
using Dispatcher.DTOs;
using Dispatcher.Infrastructure;
using Dispatcher.Models;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Services;

public class IncidentApiService
{
    private const int RecentCommentsCount = 3;

    private readonly AppDbContext _db;
    private readonly IncidentEventsService _events;

    public IncidentApiService(AppDbContext db, IncidentEventsService events)
    {
        _db = db;
        _events = events;
    }

    public async Task<List<IncidentListItemDto>> ListAsync(ClaimsPrincipal user)
    {
        return await Scoped(user)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new IncidentListItemDto
            {
                Id = i.Id,
                Title = i.Title,
                Status = i.Status.ToString(),
                Priority = i.Priority.ToString(),
                ServiceName = i.Service!.Name,
                CreatedByName = i.CreatedBy!.FullName,
                CreatedAt = i.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<IncidentDto?> GetAsync(ClaimsPrincipal user, int id)
    {
        var incident = await Scoped(user)
            .Include(i => i.Service)
            .Include(i => i.CreatedBy)
            .Include(i => i.IncidentTags).ThenInclude(it => it.Tag)
            .Include(i => i.Comments)
            .FirstOrDefaultAsync(i => i.Id == id);

        return incident == null ? null : ToDto(incident);
    }

    public async Task<IncidentV2Dto?> GetV2Async(ClaimsPrincipal user, int id)
    {
        var incident = await Scoped(user)
            .Include(i => i.Service)
            .Include(i => i.CreatedBy)
            .Include(i => i.IncidentTags).ThenInclude(it => it.Tag)
            .Include(i => i.Comments).ThenInclude(c => c.Author)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (incident == null)
        {
            return null;
        }

        var dto = ToDto(incident);
        return new IncidentV2Dto
        {
            Id = dto.Id,
            Title = dto.Title,
            Description = dto.Description,
            Status = dto.Status,
            Priority = dto.Priority,
            ServiceId = dto.ServiceId,
            ServiceName = dto.ServiceName,
            CreatedById = dto.CreatedById,
            CreatedByName = dto.CreatedByName,
            CreatedAt = dto.CreatedAt,
            ResolvedAt = dto.ResolvedAt,
            Tags = dto.Tags,
            CommentCount = dto.CommentCount,
            ResolvedByName = incident.Status is IncidentStatus.Resolved or IncidentStatus.Closed
                ? incident.CreatedBy?.FullName
                : null,
            RecentComments = incident.Comments
                .OrderByDescending(c => c.CreatedAt)
                .Take(RecentCommentsCount)
                .Select(c => new CommentDto
                {
                    Id = c.Id,
                    AuthorName = c.Author?.FullName ?? "—",
                    Content = c.Content,
                    CreatedAt = c.CreatedAt
                })
                .ToList()
        };
    }

    public async Task<(IncidentDto? Result, string? Error)> CreateAsync(ClaimsPrincipal user, CreateIncidentDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Trim().Length < 3)
        {
            return (null, "Title обязателен, минимум 3 символа.");
        }

        if (!Enum.TryParse<IncidentPriority>(dto.Priority, true, out var priority))
        {
            return (null, "Неизвестный Priority.");
        }

        if (!await _db.Services.AnyAsync(s => s.Id == dto.ServiceId))
        {
            return (null, "ServiceId указывает на несуществующий сервис.");
        }

        var incident = new Incident
        {
            Title = dto.Title.Trim(),
            Description = (dto.Description ?? string.Empty).Trim(),
            ServiceId = dto.ServiceId,
            Priority = priority,
            Status = IncidentStatus.Open,
            CreatedById = user.FindFirstValue(ClaimTypes.NameIdentifier)!,
            CreatedAt = LocalTime.Now
        };

        if (dto.Tags.Count > 0)
        {
            var tagIds = await _db.Tags.Where(t => dto.Tags.Contains(t.Name)).Select(t => t.Id).ToListAsync();
            foreach (var tagId in tagIds)
            {
                incident.IncidentTags.Add(new IncidentTag { TagId = tagId });
            }
        }

        _db.Incidents.Add(incident);
        await _db.SaveChangesAsync();

        incident.Service = await _db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == incident.ServiceId);
        await _events.IncidentCreatedAsync(incident);

        return (await GetAsync(user, incident.Id), null);
    }

    public async Task<(IncidentDto? Result, string? Error, bool Forbidden)> UpdateAsync(
        ClaimsPrincipal user, int id, UpdateIncidentDto dto)
    {
        var incident = await _db.Incidents
            .Include(i => i.Service)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (incident == null)
        {
            return (null, null, false);
        }

        if (!CanAccess(user, incident))
        {
            return (null, null, true);
        }

        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Trim().Length < 3)
        {
            return (null, "Title обязателен, минимум 3 символа.", false);
        }

        if (!Enum.TryParse<IncidentStatus>(dto.Status, true, out var status))
        {
            return (null, "Неизвестный Status.", false);
        }

        if (!Enum.TryParse<IncidentPriority>(dto.Priority, true, out var priority))
        {
            return (null, "Неизвестный Priority.", false);
        }

        incident.Title = dto.Title.Trim();
        incident.Description = (dto.Description ?? string.Empty).Trim();
        incident.Status = status;
        incident.Priority = priority;
        incident.ResolvedAt = status is IncidentStatus.Resolved or IncidentStatus.Closed
            ? incident.ResolvedAt ?? LocalTime.Now
            : null;

        await _db.SaveChangesAsync();

        await _events.StatusChangedAsync(incident, status);
        return (await GetAsync(user, incident.Id), null, false);
    }

    public async Task<(bool Deleted, bool Forbidden)> DeleteAsync(ClaimsPrincipal user, int id)
    {
        var incident = await _db.Incidents
            .Include(i => i.Service)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (incident == null)
        {
            return (false, false);
        }

        if (!CanAccess(user, incident))
        {
            return (false, true);
        }

        _db.Incidents.Remove(incident);
        await _db.SaveChangesAsync();
        return (true, false);
    }

    private IQueryable<Incident> Scoped(ClaimsPrincipal user)
    {
        var query = _db.Incidents.AsNoTracking();

        if (!user.IsInRole(AppRoles.Admin))
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            query = query.Where(i => i.CreatedById == userId || i.Service!.OwnerId == userId);
        }

        return query;
    }

    private static bool CanAccess(ClaimsPrincipal user, Incident incident)
    {
        if (user.IsInRole(AppRoles.Admin))
        {
            return true;
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return incident.CreatedById == userId || incident.Service?.OwnerId == userId;
    }

    private static IncidentDto ToDto(Incident incident)
    {
        return new IncidentDto
        {
            Id = incident.Id,
            Title = incident.Title,
            Description = incident.Description,
            Status = incident.Status.ToString(),
            Priority = incident.Priority.ToString(),
            ServiceId = incident.ServiceId,
            ServiceName = incident.Service?.Name,
            CreatedById = incident.CreatedById,
            CreatedByName = incident.CreatedBy?.FullName,
            CreatedAt = incident.CreatedAt,
            ResolvedAt = incident.ResolvedAt,
            Tags = incident.IncidentTags.Select(it => it.Tag?.Name ?? string.Empty).ToList(),
            CommentCount = incident.Comments.Count
        };
    }
}
