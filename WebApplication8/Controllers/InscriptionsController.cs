using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

public class InscriptionsController : Controller
{
    private readonly ConferencesContext _context;

    public InscriptionsController(ConferencesContext context)
    {
        _context = context;
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index(string? recherche, int? conferenceId, int? statut, bool? estPresent)
    {
        var query = _context.Inscriptions
            .AsNoTracking()
            .Include(i => i.Conference)
            .Include(i => i.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim();
            query = query.Where(i =>
                i.User.Nom.Contains(terme) ||
                i.User.Prenom.Contains(terme) ||
                (i.User.Email != null && i.User.Email.Contains(terme)) ||
                (i.User.UserName != null && i.User.UserName.Contains(terme)) ||
                i.Conference.Titre.Contains(terme));
        }

        if (conferenceId.HasValue)
        {
            query = query.Where(i => i.ConferenceId == conferenceId.Value);
        }

        if (statut.HasValue)
        {
            query = query.Where(i => i.Statut == statut.Value);
        }

        if (estPresent.HasValue)
        {
            query = query.Where(i => i.EstPresent == estPresent.Value);
        }

        var inscriptions = await query
            .OrderByDescending(i => i.DateInscription)
            .ToListAsync();

        var conferencesDisponibles = await _context.Conferences
            .AsNoTracking()
            .OrderBy(c => c.DateDebut)
            .ThenBy(c => c.Titre)
            .Select(c => new SelectListItem(
                c.Titre,
                c.Id.ToString(),
                conferenceId.HasValue && c.Id == conferenceId.Value))
            .ToListAsync();

        var vm = new InscriptionAdminIndexViewModel
        {
            Recherche = recherche,
            ConferenceId = conferenceId,
            Statut = statut,
            EstPresent = estPresent,
            ConferencesDisponibles = conferencesDisponibles,
            StatutsDisponibles = StatutInscriptionHelper.GetStatutsPourFiltre(statut),
            Inscriptions = inscriptions
        };

        return View(vm);
    }

    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> MesInscriptions()
    {
        var userId = await ResoudreUtilisateurConnecteIdAsync();
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var mesInscriptions = await _context.Inscriptions
            .AsNoTracking()
            .Include(i => i.Conference)
                .ThenInclude(c => c.Inscriptions)
            .Where(i => i.UserId == userId)
            .OrderByDescending(i => i.DateInscription)
            .ToListAsync();

        var items = mesInscriptions.Select(i =>
        {
            int placesOccupees = i.Conference.Inscriptions
                .Count(x => x.Statut != (int)StatutInscription.Annulee);
            int placesRestantes = Math.Max(0, i.Conference.CapaciteMax - placesOccupees);

            var statut = (StatutInscription)i.Statut;
            bool peutAnnuler = statut is StatutInscription.EnAttente or StatutInscription.Confirmee;
            bool peutTelecharger = statut == StatutInscription.Confirmee
                                   && i.EstPresent
                                   && i.Conference.Statut == (int)StatutConference.Terminee;

            return new MesInscriptionsItemViewModel
            {
                Inscription = i,
                PlacesRestantes = placesRestantes,
                PeutAnnuler = peutAnnuler,
                PeutTelechargerAttestation = peutTelecharger
            };
        }).ToList();

        var mesConferenceIds = mesInscriptions.Select(i => i.ConferenceId).ToHashSet();

        var conferencesPubliees = await _context.Conferences
            .AsNoTracking()
            .Include(c => c.Inscriptions)
            .Where(c => c.Statut == (int)StatutConference.Publiee)
            .OrderBy(c => c.DateDebut)
            .ToListAsync();

        var conferencesOuvertes = conferencesPubliees.Select(c =>
        {
            int placesOccupees = c.Inscriptions.Count(x => x.Statut != (int)StatutInscription.Annulee);
            return new ConferenceOuverteItemViewModel
            {
                Conference = c,
                PlacesRestantes = Math.Max(0, c.CapaciteMax - placesOccupees),
                DejaInscrit = mesConferenceIds.Contains(c.Id)
            };
        }).ToList();

        return View(new MesInscriptionsViewModel
        {
            Inscriptions = items,
            ConferencesPubliees = conferencesOuvertes
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> SInscrire(int conferenceId, string? returnUrl = null)
    {
        var userId = await ResoudreUtilisateurConnecteIdAsync();
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var conference = await _context.Conferences
            .Include(c => c.Inscriptions)
            .FirstOrDefaultAsync(c => c.Id == conferenceId);

        if (conference == null)
        {
            TempData["ErrorMessage"] = "La conférence demandée est introuvable.";
            return RedirectLocalOuMesInscriptions(returnUrl);
        }

        if (conference.Statut != (int)StatutConference.Publiee)
        {
            TempData["ErrorMessage"] = "L'inscription n'est possible que pour une conférence publiée.";
            return RedirectLocalOuMesInscriptions(returnUrl);
        }

        var inscriptionExistante = conference.Inscriptions.FirstOrDefault(i => i.UserId == userId);
        if (inscriptionExistante != null)
        {
            TempData["ErrorMessage"] = (StatutInscription)inscriptionExistante.Statut == StatutInscription.Annulee
                ? "Vous avez déjà une inscription annulée pour cette conférence."
                : "Vous êtes déjà inscrit(e) à cette conférence.";
            return RedirectLocalOuMesInscriptions(returnUrl);
        }

        int placesOccupees = conference.Inscriptions.Count(i => i.Statut != (int)StatutInscription.Annulee);
        if (placesOccupees >= conference.CapaciteMax)
        {
            TempData["ErrorMessage"] = "Inscription impossible : la capacité maximale de cette conférence est atteinte.";
            return RedirectLocalOuMesInscriptions(returnUrl);
        }

        var inscription = new Inscription
        {
            ConferenceId = conference.Id,
            UserId = userId,
            DateInscription = DateTime.Now,
            Statut = (int)StatutInscription.EnAttente,
            EstPresent = false
        };

        _context.Inscriptions.Add(inscription);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Votre inscription à « {conference.Titre} » a été enregistrée (statut : En attente).";
        return RedirectLocalOuMesInscriptions(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> Annuler(int id)
    {
        var userId = await ResoudreUtilisateurConnecteIdAsync();
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var inscription = await _context.Inscriptions
            .Include(i => i.Conference)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (inscription == null || inscription.UserId != userId)
        {
            return NotFound();
        }

        var statutActuel = (StatutInscription)inscription.Statut;
        if (!StatutInscriptionHelper.EstTransitionValide(statutActuel, StatutInscription.Annulee))
        {
            TempData["ErrorMessage"] = StatutInscriptionHelper.GetMessageErreurTransition(statutActuel, StatutInscription.Annulee);
            return RedirectToAction(nameof(MesInscriptions));
        }

        inscription.Statut = (int)StatutInscription.Annulee;
        inscription.EstPresent = false;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Votre inscription à « {inscription.Conference.Titre} » a été annulée.";
        return RedirectToAction(nameof(MesInscriptions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Confirmer(int id, string? recherche, int? conferenceId, int? statut, bool? estPresent)
    {
        var inscription = await _context.Inscriptions
            .Include(i => i.Conference)
                .ThenInclude(c => c.Inscriptions)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (inscription == null)
        {
            return NotFound();
        }

        var statutActuel = (StatutInscription)inscription.Statut;
        if (!StatutInscriptionHelper.EstTransitionValide(statutActuel, StatutInscription.Confirmee))
        {
            TempData["ErrorMessage"] = StatutInscriptionHelper.GetMessageErreurTransition(statutActuel, StatutInscription.Confirmee);
            return RedirectToAction(nameof(Index), new { recherche, conferenceId, statut, estPresent });
        }

        int placesConfirmees = inscription.Conference.Inscriptions
            .Count(i => i.Id != inscription.Id && i.Statut == (int)StatutInscription.Confirmee);
        if (placesConfirmees >= inscription.Conference.CapaciteMax)
        {
            TempData["ErrorMessage"] = "Confirmation impossible : la capacité maximale de la conférence est atteinte.";
            return RedirectToAction(nameof(Index), new { recherche, conferenceId, statut, estPresent });
        }

        inscription.Statut = (int)StatutInscription.Confirmee;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "L'inscription a été confirmée.";
        return RedirectToAction(nameof(Index), new { recherche, conferenceId, statut, estPresent });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Refuser(int id, string? recherche, int? conferenceId, int? statut, bool? estPresent)
    {
        var inscription = await _context.Inscriptions.FirstOrDefaultAsync(i => i.Id == id);
        if (inscription == null)
        {
            return NotFound();
        }

        var statutActuel = (StatutInscription)inscription.Statut;
        if (!StatutInscriptionHelper.EstTransitionValide(statutActuel, StatutInscription.Annulee))
        {
            TempData["ErrorMessage"] = StatutInscriptionHelper.GetMessageErreurTransition(statutActuel, StatutInscription.Annulee);
            return RedirectToAction(nameof(Index), new { recherche, conferenceId, statut, estPresent });
        }

        inscription.Statut = (int)StatutInscription.Annulee;
        inscription.EstPresent = false;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = statutActuel == StatutInscription.EnAttente
            ? "L'inscription a été refusée (statut : Annulée)."
            : "L'inscription a été annulée.";
        return RedirectToAction(nameof(Index), new { recherche, conferenceId, statut, estPresent });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MarquerPresence(int id, bool present, string? recherche, int? conferenceId, int? statut, bool? estPresent)
    {
        var inscription = await _context.Inscriptions.FirstOrDefaultAsync(i => i.Id == id);
        if (inscription == null)
        {
            return NotFound();
        }

        if (present && inscription.Statut != (int)StatutInscription.Confirmee)
        {
            TempData["ErrorMessage"] = "La présence ne peut être validée que pour une inscription confirmée.";
            return RedirectToAction(nameof(Index), new { recherche, conferenceId, statut, estPresent });
        }

        inscription.EstPresent = present;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = present
            ? "La présence du participant a été enregistrée."
            : "La présence du participant a été retirée.";
        return RedirectToAction(nameof(Index), new { recherche, conferenceId, statut, estPresent });
    }

    private IActionResult RedirectLocalOuMesInscriptions(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(MesInscriptions));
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
