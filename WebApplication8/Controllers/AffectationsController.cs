using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

public class AffectationsController : Controller
{
    private readonly ConferencesContext _context;

    public AffectationsController(ConferencesContext context)
    {
        _context = context;
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index(int? conferenceId, int? sessionId)
    {
        var query = _context.Sessions
            .AsNoTracking()
            .Include(s => s.Conference)
            .Include(s => s.Salle)
            .Include(s => s.Intervenants)
            .AsQueryable();

        if (conferenceId.HasValue)
        {
            query = query.Where(s => s.ConferenceId == conferenceId.Value);
        }

        if (sessionId.HasValue)
        {
            query = query.Where(s => s.Id == sessionId.Value);
        }

        var sessions = await query
            .OrderBy(s => s.Debut)
            .ThenBy(s => s.Titre)
            .ToListAsync();

        var conferencesDisponibles = await _context.Conferences
            .AsNoTracking()
            .OrderBy(c => c.DateDebut)
            .ThenBy(c => c.Titre)
            .Select(c => new SelectListItem(
                $"{c.Titre} ({c.DateDebut:dd/MM/yyyy} - {c.DateFin:dd/MM/yyyy})",
                c.Id.ToString(),
                conferenceId.HasValue && c.Id == conferenceId.Value))
            .ToListAsync();

        var sessionsDisponibles = await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Conference)
            .OrderBy(s => s.Debut)
            .Select(s => new SelectListItem(
                $"{s.Titre} — {s.Conference.Titre} ({s.Debut:dd/MM/yyyy HH:mm} - {s.Fin:HH:mm})",
                s.Id.ToString(),
                sessionId.HasValue && s.Id == sessionId.Value))
            .ToListAsync();

        var intervenantsDisponibles = await _context.Intervenants
            .AsNoTracking()
            .OrderBy(i => i.Nom)
            .ThenBy(i => i.Prenom)
            .Select(i => new SelectListItem(
                $"{i.Prenom} {i.Nom} ({i.Etablissement})",
                i.Id.ToString()))
            .ToListAsync();

        var vm = new AffectationsIndexViewModel
        {
            ConferenceId = conferenceId,
            SessionId = sessionId,
            Formulaire = new AffectationFormViewModel
            {
                SessionId = sessionId ?? 0
            },
            ConferencesDisponibles = conferencesDisponibles,
            SessionsDisponibles = sessionsDisponibles,
            IntervenantsDisponibles = intervenantsDisponibles,
            Sessions = sessions
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Ajouter(int sessionId, int intervenantId, int? conferenceIdFiltre, int? sessionIdFiltre)
    {
        if (sessionId <= 0 || intervenantId <= 0)
        {
            TempData["ErrorMessage"] = "Veuillez sélectionner une session et un intervenant valides.";
            return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
        }

        var session = await _context.Sessions
            .Include(s => s.Intervenants)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            TempData["ErrorMessage"] = "La session sélectionnée est introuvable.";
            return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
        }

        var intervenant = await _context.Intervenants
            .Include(i => i.Sessions)
            .FirstOrDefaultAsync(i => i.Id == intervenantId);

        if (intervenant == null)
        {
            TempData["ErrorMessage"] = "L'intervenant sélectionné est introuvable.";
            return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
        }

        if (session.Intervenants.Any(i => i.Id == intervenantId))
        {
            TempData["ErrorMessage"] = $"{intervenant.Prenom} {intervenant.Nom} est déjà affecté(e) à la session « {session.Titre} ».";
            return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
        }

        var sessionSimultane = intervenant.Sessions
            .Where(s => s.Id != session.Id && s.Debut < session.Fin && s.Fin > session.Debut)
            .OrderBy(s => s.Debut)
            .FirstOrDefault();

        if (sessionSimultane != null)
        {
            TempData["ErrorMessage"] =
                $"Affectation impossible : {intervenant.Prenom} {intervenant.Nom} est déjà affecté(e) à une session simultanée (« {sessionSimultane.Titre} », du {sessionSimultane.Debut:dd/MM/yyyy HH:mm} au {sessionSimultane.Fin:dd/MM/yyyy HH:mm}).";
            return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
        }

        session.Intervenants.Add(intervenant);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"{intervenant.Prenom} {intervenant.Nom} a été ajouté(e) à la session « {session.Titre} ».";
        return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Retirer(int sessionId, int intervenantId, int? conferenceIdFiltre, int? sessionIdFiltre)
    {
        var session = await _context.Sessions
            .Include(s => s.Intervenants)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            TempData["ErrorMessage"] = "La session sélectionnée est introuvable.";
            return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
        }

        var intervenant = session.Intervenants.FirstOrDefault(i => i.Id == intervenantId);
        if (intervenant == null)
        {
            TempData["ErrorMessage"] = "Cet intervenant n'est pas affecté à cette session.";
            return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
        }

        session.Intervenants.Remove(intervenant);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"{intervenant.Prenom} {intervenant.Nom} a été retiré(e) de la session « {session.Titre} ».";
        return RedirectToAction(nameof(Index), new { conferenceId = conferenceIdFiltre, sessionId = sessionIdFiltre });
    }

    [Authorize(Roles = "Intervenant")]
    public async Task<IActionResult> MesSessions(int? conferenceId)
    {
        var userId = await ResoudreUtilisateurConnecteIdAsync();
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var intervenant = await _context.Intervenants
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.UserId == userId);

        if (intervenant == null)
        {
            return View(new MesSessionsViewModel
            {
                Intervenant = null
            });
        }

        var toutesMesSessions = await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Conference)
            .Include(s => s.Salle)
            .Include(s => s.Intervenants)
            .Where(s => s.Intervenants.Any(i => i.Id == intervenant.Id))
            .OrderBy(s => s.Debut)
            .ThenBy(s => s.Fin)
            .ToListAsync();

        var conferencesDisponibles = toutesMesSessions
            .Where(s => s.Conference != null)
            .Select(s => s.Conference)
            .DistinctBy(c => c.Id)
            .OrderBy(c => c.DateDebut)
            .Select(c => new SelectListItem(
                c.Titre,
                c.Id.ToString(),
                conferenceId.HasValue && c.Id == conferenceId.Value))
            .ToList();

        var sessionsFiltrees = conferenceId.HasValue
            ? toutesMesSessions.Where(s => s.ConferenceId == conferenceId.Value).ToList()
            : toutesMesSessions;

        var vm = new MesSessionsViewModel
        {
            Intervenant = intervenant,
            ConferenceId = conferenceId,
            ConferencesDisponibles = conferencesDisponibles,
            Sessions = sessionsFiltrees
        };

        return View(vm);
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
}
