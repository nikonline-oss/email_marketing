using EmailMarketing.Web.Models;
using EmailMarketing.Web.Security;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

[Route("Users")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class UsersController : AuthorizedControllerBase
{
    private readonly WebUserStore _users;

    public UsersController(WebUserStore users)
    {
        _users = users;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        return View(new UserIndexViewModel
        {
            Users = await _users.ListAsync()
        });
    }

    [HttpGet("Edit/{userName?}")]
    public async Task<IActionResult> Edit(string? userName)
    {
        var model = new UserEditViewModel { UserName = userName };

        if (string.IsNullOrWhiteSpace(userName))
        {
            model.Form = new UserFormModel { Roles = [AppRoles.Viewer] };
            return View(model);
        }

        var user = await _users.FindAsync(userName);
        if (user is null)
        {
            return RedirectWithError(nameof(Index), null, "Пользователь не найден.");
        }

        model.Form = new UserFormModel
        {
            UserName = user.UserName,
            DisplayName = user.DisplayName,
            Roles = user.Roles.ToList()
        };

        return View(model);
    }

    [HttpPost("Edit/{userName?}")]
    public async Task<IActionResult> Edit(string? userName, UserEditViewModel model)
    {
        var isEdit = !string.IsNullOrWhiteSpace(userName);
        model.UserName = userName;

        if (isEdit)
        {
            model.Form.UserName = userName!;
        }

        try
        {
            if (!isEdit)
            {
                if (string.IsNullOrWhiteSpace(model.Form.UserName))
                {
                    ModelState.AddModelError("Form.UserName", "Введите логин.");
                }

                if (string.IsNullOrWhiteSpace(model.Form.Password))
                {
                    ModelState.AddModelError("Form.Password", "Введите пароль.");
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                await _users.CreateAsync(
                    model.Form.UserName,
                    model.Form.DisplayName ?? string.Empty,
                    model.Form.Password!,
                    model.Form.Roles);
                return RedirectWithSuccess(
                    nameof(Index),
                    null,
                    $"Пользователь «{model.Form.UserName}» создан.");
            }

            var existing = await _users.FindAsync(userName);
            if (existing is null)
            {
                return RedirectWithError(nameof(Index), null, "Пользователь не найден.");
            }

            if (existing.Roles.Contains(AppRoles.Admin) &&
                !model.Form.Roles.Contains(AppRoles.Admin))
            {
                var users = await _users.ListAsync();
                if (users.Count(item => item.Roles.Contains(AppRoles.Admin)) <= 1)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Нельзя снять роль администратора с последнего администратора.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await _users.UpdateAsync(
                existing.UserName,
                model.Form.DisplayName ?? string.Empty,
                model.Form.Roles,
                model.Form.Password);
            return RedirectWithSuccess(
                nameof(Index),
                null,
                $"Пользователь «{existing.UserName}» сохранён.");
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    [HttpPost("Delete/{userName}")]
    public async Task<IActionResult> Delete(string userName)
    {
        if (string.Equals(userName, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
        {
            return RedirectWithError(nameof(Index), null, "Нельзя удалить собственную учётную запись.");
        }

        var users = await _users.ListAsync();
        var target = users.FirstOrDefault(item =>
            string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase));
        if (target is null)
        {
            return RedirectWithError(nameof(Index), null, "Пользователь не найден.");
        }

        if (target.Roles.Contains(AppRoles.Admin) &&
            users.Count(item => item.Roles.Contains(AppRoles.Admin)) <= 1)
        {
            return RedirectWithError(nameof(Index), null, "Нельзя удалить последнего администратора.");
        }

        await _users.DeleteAsync(target.UserName);
        return RedirectWithSuccess(
            nameof(Index),
            null,
            $"Пользователь «{target.UserName}» удалён.");
    }
}
