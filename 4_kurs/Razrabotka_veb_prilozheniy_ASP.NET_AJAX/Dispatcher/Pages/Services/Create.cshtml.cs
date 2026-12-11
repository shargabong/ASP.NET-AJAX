using System.ComponentModel.DataAnnotations;
using Dispatcher.Data;
using Dispatcher.Infrastructure;
using Dispatcher.Models;
using Dispatcher.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages.Services;

[Authorize(Roles = AppRoles.Admin)]
public class CreateModel : PageModel
{
    private readonly AppDbContext _db;

    public CreateModel(AppDbContext db)
    {
        _db = db;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public SelectList Owners { get; private set; } = default!;

    public class InputModel
    {
        [Required(ErrorMessage = "Укажите название")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "От 2 до 100 символов")]
        [Display(Name = "Название")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Не длиннее 500 символов")]
        [Display(Name = "Описание")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Выберите ответственного")]
        [Display(Name = "Ответственный")]
        public string OwnerId { get; set; } = string.Empty;
    }

    public async Task OnGetAsync()
    {
        await LoadOwnersAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadOwnersAsync();
            return Page();
        }

        if (await _db.Services.AnyAsync(s => s.Name == Input.Name))
        {
            ModelState.AddModelError(nameof(Input.Name), "Сервис с таким названием уже есть");
            await LoadOwnersAsync();
            return Page();
        }

        if (!await _db.Users.AnyAsync(u => u.Id == Input.OwnerId))
        {
            ModelState.AddModelError(nameof(Input.OwnerId), "Выберите пользователя из списка");
            await LoadOwnersAsync();
            return Page();
        }

        var service = new Service
        {
            Name = Input.Name.Trim(),
            Description = Input.Description.Trim(),
            OwnerId = Input.OwnerId,
            CreatedAt = LocalTime.Now
        };

        _db.Services.Add(service);
        await _db.SaveChangesAsync();

        TempData["Flash"] = "Сервис добавлен на мониторинг.";
        return RedirectToPage("/Services/Index");
    }

    private async Task LoadOwnersAsync()
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();
        Owners = new SelectList(users, nameof(AppUser.Id), nameof(AppUser.FullName));
    }
}
