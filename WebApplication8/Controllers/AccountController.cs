using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

public class AccountController : Controller
{
    private static readonly string[] RolesApplication = { "Admin", "Participant", "Intervenant" };
    private static readonly string[] RolesInscriptionPublique = { "Participant", "Intervenant" };

    private readonly ConferencesContext _context;
    private readonly PasswordHasher<AspNetUser> _passwordHasher = new();

    public AccountController(ConferencesContext context)
    {
        _context = context;
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Conferences");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var identifiant = model.Identifiant.Trim();
        var normalized = identifiant.ToUpperInvariant();

        var user = await _context.AspNetUsers
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u =>
                u.NormalizedEmail == normalized ||
                u.NormalizedUserName == normalized ||
                u.Email == identifiant ||
                u.UserName == identifiant);

        if (user == null || string.IsNullOrEmpty(user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Identifiant ou mot de passe incorrect.");
            return View(model);
        }

        PasswordVerificationResult verification;
        try
        {
            verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.MotDePasse);
        }
        catch (FormatException)
        {
            verification = PasswordVerificationResult.Failed;
        }

        if (verification == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Identifiant ou mot de passe incorrect.");
            return View(model);
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, model.MotDePasse);
            await _context.SaveChangesAsync();
        }

        await SignInUserAsync(user, model.SeSouvenirDeMoi);

        TempData["SuccessMessage"] = $"Bienvenue, {user.Prenom} {user.Nom} !";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Conferences");
    }

    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Conferences");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!RolesInscriptionPublique.Contains(model.Role))
        {
            ModelState.AddModelError(
                nameof(model.Role),
                "Le type de compte sélectionné n'est pas autorisé à l'inscription.");
        }

        var emailTrim = model.Email.Trim();
        var normalizedEmail = emailTrim.ToUpperInvariant();

        bool emailExiste = await _context.AspNetUsers
            .AsNoTracking()
            .AnyAsync(u => u.NormalizedEmail == normalizedEmail || u.NormalizedUserName == normalizedEmail);

        if (emailExiste)
        {
            ModelState.AddModelError(nameof(model.Email), "Cette adresse e-mail est déjà utilisée.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var roleEntity = await ObtenirOuCreerRoleAsync(model.Role);

        var user = new AspNetUser
        {
            Id = Guid.NewGuid().ToString(),
            Prenom = model.Prenom.Trim(),
            Nom = model.Nom.Trim(),
            UserName = emailTrim,
            NormalizedUserName = normalizedEmail,
            Email = emailTrim,
            NormalizedEmail = normalizedEmail,
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString()
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, model.MotDePasse);
        user.Roles.Add(roleEntity);

        _context.AspNetUsers.Add(user);
        await _context.SaveChangesAsync();

        await SignInUserAsync(user, isPersistent: false);

        TempData["SuccessMessage"] = $"Votre compte ({model.Role}) a été créé avec succès.";
        return RedirectToAction("Index", "Conferences");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["SuccessMessage"] = "Vous êtes maintenant déconnecté(e).";
        return RedirectToAction("Index", "Conferences");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GestionRoles()
    {
        var users = await _context.AspNetUsers
            .AsNoTracking()
            .Include(u => u.Roles)
            .OrderBy(u => u.Nom)
            .ThenBy(u => u.Prenom)
            .ToListAsync();

        var vm = new GestionRolesViewModel
        {
            Utilisateurs = users.Select(u => new UtilisateurRoleItemViewModel
            {
                UserId = u.Id,
                NomComplet = $"{u.Prenom} {u.Nom}".Trim(),
                Email = u.Email ?? u.UserName ?? string.Empty,
                RolesActuels = u.Roles
                    .Where(r => !string.IsNullOrEmpty(r.Name))
                    .Select(r => r.Name!)
                    .OrderBy(n => n)
                    .ToList()
            }).ToList(),
            TousLesRoles = RolesApplication.ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AttribuerRole(string userId, string role)
    {
        if (string.IsNullOrWhiteSpace(userId) || !RolesApplication.Contains(role))
        {
            TempData["ErrorMessage"] = "Utilisateur ou rôle invalide.";
            return RedirectToAction(nameof(GestionRoles));
        }

        var user = await _context.AspNetUsers
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            TempData["ErrorMessage"] = "Utilisateur introuvable.";
            return RedirectToAction(nameof(GestionRoles));
        }

        if (user.Roles.Any(r => r.Name == role))
        {
            TempData["ErrorMessage"] = $"{user.Prenom} {user.Nom} possède déjà le rôle « {role} ».";
            return RedirectToAction(nameof(GestionRoles));
        }

        var roleEntity = await ObtenirOuCreerRoleAsync(role);
        user.Roles.Add(roleEntity);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Le rôle « {role} » a été attribué à {user.Prenom} {user.Nom}.";
        return RedirectToAction(nameof(GestionRoles));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RetirerRole(string userId, string role)
    {
        if (string.IsNullOrWhiteSpace(userId) || !RolesApplication.Contains(role))
        {
            TempData["ErrorMessage"] = "Utilisateur ou rôle invalide.";
            return RedirectToAction(nameof(GestionRoles));
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == currentUserId && role == "Admin")
        {
            TempData["ErrorMessage"] = "Vous ne pouvez pas retirer votre propre rôle Administrateur.";
            return RedirectToAction(nameof(GestionRoles));
        }

        var user = await _context.AspNetUsers
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            TempData["ErrorMessage"] = "Utilisateur introuvable.";
            return RedirectToAction(nameof(GestionRoles));
        }

        var roleToRemove = user.Roles.FirstOrDefault(r => r.Name == role);
        if (roleToRemove == null)
        {
            TempData["ErrorMessage"] = $"{user.Prenom} {user.Nom} ne possède pas le rôle « {role} ».";
            return RedirectToAction(nameof(GestionRoles));
        }

        user.Roles.Remove(roleToRemove);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Le rôle « {role} » a été retiré à {user.Prenom} {user.Nom}.";
        return RedirectToAction(nameof(GestionRoles));
    }

    private async Task<AspNetRole> ObtenirOuCreerRoleAsync(string roleName)
    {
        var normalized = roleName.ToUpperInvariant();
        var role = await _context.AspNetRoles
            .FirstOrDefaultAsync(r => r.NormalizedName == normalized || r.Name == roleName);

        if (role != null)
        {
            return role;
        }

        role = new AspNetRole
        {
            Id = Guid.NewGuid().ToString(),
            Name = roleName,
            NormalizedName = normalized,
            ConcurrencyStamp = Guid.NewGuid().ToString()
        };

        _context.AspNetRoles.Add(role);
        await _context.SaveChangesAsync();
        return role;
    }

    private async Task SignInUserAsync(AspNetUser user, bool isPersistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new("FullName", $"{user.Prenom} {user.Nom}".Trim())
        };

        foreach (var role in user.Roles.Where(r => !string.IsNullOrWhiteSpace(r.Name)))
        {
            claims.Add(new Claim(ClaimTypes.Role, role.Name!));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = isPersistent
            });
    }
}
