using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

public class IntervenantsController : Controller
{
    private readonly ConferencesContext _context;

    public IntervenantsController(ConferencesContext context)
    {
        _context = context;
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index(string? rechercheNom, string? rechercheEtablissement)
    {
        var query = _context.Intervenants
            .AsNoTracking()
            .Include(i => i.User)
            .Include(i => i.Sessions)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(rechercheNom))
        {
            var termeNom = rechercheNom.Trim();
            query = query.Where(i => i.Nom.Contains(termeNom) || i.Prenom.Contains(termeNom));
        }

        if (!string.IsNullOrWhiteSpace(rechercheEtablissement))
        {
            var termeEtab = rechercheEtablissement.Trim();
            query = query.Where(i => i.Etablissement.Contains(termeEtab));
        }

        var intervenants = await query
            .OrderBy(i => i.Nom)
            .ThenBy(i => i.Prenom)
            .ToListAsync();

        var vm = new IntervenantIndexViewModel
        {
            RechercheNom = rechercheNom,
            RechercheEtablissement = rechercheEtablissement,
            Intervenants = intervenants
        };

        return View(vm);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var intervenant = await _context.Intervenants
            .AsNoTracking()
            .Include(i => i.User)
            .Include(i => i.Sessions.OrderBy(s => s.Debut))
                .ThenInclude(s => s.Conference)
            .Include(i => i.Sessions)
                .ThenInclude(s => s.Salle)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (intervenant == null)
        {
            return NotFound();
        }

        return View(intervenant);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var model = new IntervenantFormViewModel
        {
            UtilisateursDisponibles = await GetUtilisateursSelectListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(IntervenantFormViewModel model)
    {
        await ValiderUserIdAsync(model.UserId);

        if (!ModelState.IsValid)
        {
            model.UtilisateursDisponibles = await GetUtilisateursSelectListAsync(model.UserId);
            return View(model);
        }

        var intervenant = new Intervenant
        {
            Nom = model.Nom.Trim(),
            Prenom = model.Prenom.Trim(),
            Email = model.Email.Trim(),
            Etablissement = model.Etablissement.Trim(),
            Biographie = model.Biographie.Trim(),
            UserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId.Trim()
        };

        _context.Intervenants.Add(intervenant);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "L'intervenant a été créé avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var intervenant = await _context.Intervenants.FindAsync(id);
        if (intervenant == null)
        {
            return NotFound();
        }

        var model = new IntervenantFormViewModel
        {
            Id = intervenant.Id,
            Nom = intervenant.Nom,
            Prenom = intervenant.Prenom,
            Email = intervenant.Email,
            Etablissement = intervenant.Etablissement,
            Biographie = intervenant.Biographie,
            UserId = intervenant.UserId,
            UtilisateursDisponibles = await GetUtilisateursSelectListAsync(intervenant.UserId)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, IntervenantFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var intervenant = await _context.Intervenants.FindAsync(id);
        if (intervenant == null)
        {
            return NotFound();
        }

        await ValiderUserIdAsync(model.UserId, id);

        if (!ModelState.IsValid)
        {
            model.UtilisateursDisponibles = await GetUtilisateursSelectListAsync(model.UserId);
            return View(model);
        }

        intervenant.Nom = model.Nom.Trim();
        intervenant.Prenom = model.Prenom.Trim();
        intervenant.Email = model.Email.Trim();
        intervenant.Etablissement = model.Etablissement.Trim();
        intervenant.Biographie = model.Biographie.Trim();
        intervenant.UserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId.Trim();

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "L'intervenant a été modifié avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var intervenant = await _context.Intervenants
            .AsNoTracking()
            .Include(i => i.User)
            .Include(i => i.Sessions)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (intervenant == null)
        {
            return NotFound();
        }

        return View(intervenant);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var intervenant = await _context.Intervenants
            .Include(i => i.User)
            .Include(i => i.Sessions)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (intervenant == null)
        {
            return NotFound();
        }

        try
        {
            intervenant.Sessions.Clear();
            _context.Intervenants.Remove(intervenant);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "L'intervenant a été supprimé avec succès.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Impossible de supprimer cet intervenant en raison d'une contrainte en base de données.");
            return View("Delete", intervenant);
        }
    }

    [Authorize(Roles = "Intervenant")]
    public async Task<IActionResult> MonProfil()
    {
        var userId = await ResoudreUtilisateurConnecteIdAsync();
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var intervenant = await _context.Intervenants
            .AsNoTracking()
            .Include(i => i.Sessions.OrderBy(s => s.Debut))
                .ThenInclude(s => s.Conference)
            .Include(i => i.Sessions)
                .ThenInclude(s => s.Salle)
            .FirstOrDefaultAsync(i => i.UserId == userId);

        if (intervenant != null)
        {
            return View(new MonProfilIntervenantViewModel
            {
                Id = intervenant.Id,
                ProfilExiste = true,
                Nom = intervenant.Nom,
                Prenom = intervenant.Prenom,
                Email = intervenant.Email,
                Etablissement = intervenant.Etablissement,
                Biographie = intervenant.Biographie,
                Sessions = intervenant.Sessions.ToList()
            });
        }

        var utilisateur = await _context.AspNetUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        return View(new MonProfilIntervenantViewModel
        {
            ProfilExiste = false,
            Nom = utilisateur?.Nom ?? string.Empty,
            Prenom = utilisateur?.Prenom ?? string.Empty,
            Email = utilisateur?.Email ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Intervenant")]
    public async Task<IActionResult> MonProfil(MonProfilIntervenantViewModel model)
    {
        var userId = await ResoudreUtilisateurConnecteIdAsync();
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var intervenant = await _context.Intervenants
            .Include(i => i.Sessions.OrderBy(s => s.Debut))
                .ThenInclude(s => s.Conference)
            .Include(i => i.Sessions)
                .ThenInclude(s => s.Salle)
            .FirstOrDefaultAsync(i => i.UserId == userId);

        if (!ModelState.IsValid)
        {
            model.ProfilExiste = intervenant != null;
            model.Sessions = intervenant?.Sessions.ToList() ?? new List<Session>();
            return View(model);
        }

        if (intervenant == null)
        {
            intervenant = new Intervenant
            {
                Nom = model.Nom.Trim(),
                Prenom = model.Prenom.Trim(),
                Email = model.Email.Trim(),
                Etablissement = model.Etablissement.Trim(),
                Biographie = model.Biographie.Trim(),
                UserId = userId
            };
            _context.Intervenants.Add(intervenant);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Votre profil intervenant a été créé avec succès.";
        }
        else
        {
            intervenant.Nom = model.Nom.Trim();
            intervenant.Prenom = model.Prenom.Trim();
            intervenant.Email = model.Email.Trim();
            intervenant.Etablissement = model.Etablissement.Trim();
            intervenant.Biographie = model.Biographie.Trim();
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Votre profil intervenant a été mis à jour avec succès.";
        }

        return RedirectToAction(nameof(MonProfil));
    }

    private async Task<string?> ResoudreUtilisateurConnecteIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            bool existe = await _context.AspNetUsers.AsNoTracking().AnyAsync(u => u.Id == userId);
            if (existe)
            {
                return userId;
            }
        }

        var userName = User.Identity?.Name;
        if (!string.IsNullOrWhiteSpace(userName))
        {
            var user = await _context.AspNetUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserName == userName || u.Email == userName);
            return user?.Id;
        }

        return null;
    }

    private async Task ValiderUserIdAsync(string? userId, int? currentIntervenantId = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        bool userExiste = await _context.AspNetUsers.AsNoTracking().AnyAsync(u => u.Id == userId);
        if (!userExiste)
        {
            ModelState.AddModelError(nameof(IntervenantFormViewModel.UserId), "Le compte utilisateur sélectionné est introuvable.");
            return;
        }

        bool dejaLie = await _context.Intervenants
            .AsNoTracking()
            .AnyAsync(i => i.UserId == userId && (!currentIntervenantId.HasValue || i.Id != currentIntervenantId.Value));

        if (dejaLie)
        {
            ModelState.AddModelError(
                nameof(IntervenantFormViewModel.UserId),
                "Ce compte utilisateur est déjà associé à un autre intervenant.");
        }
    }

    private async Task<List<SelectListItem>> GetUtilisateursSelectListAsync(string? selectedUserId = null)
    {
        var utilisateurs = await _context.AspNetUsers
            .AsNoTracking()
            .OrderBy(u => u.Nom)
            .ThenBy(u => u.Prenom)
            .Select(u => new SelectListItem(
                $"{u.Prenom} {u.Nom} ({u.Email ?? u.UserName})",
                u.Id,
                selectedUserId != null && u.Id == selectedUserId))
            .ToListAsync();

        return utilisateurs;
    }
}
