using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

[Authorize(Roles = "Admin")]
public class SessionsController : Controller
{
    private readonly ConferencesContext _context;

    public SessionsController(ConferencesContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? recherche, int? conferenceId, int? salleId, DateTime? dateFiltre)
    {
        var query = _context.Sessions
            .AsNoTracking()
            .Include(s => s.Conference)
            .Include(s => s.Salle)
            .Include(s => s.Intervenants)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim();
            query = query.Where(s => s.Titre.Contains(terme));
        }

        if (conferenceId.HasValue)
        {
            query = query.Where(s => s.ConferenceId == conferenceId.Value);
        }

        if (salleId.HasValue)
        {
            query = query.Where(s => s.SalleId == salleId.Value);
        }

        if (dateFiltre.HasValue)
        {
            var debutJour = dateFiltre.Value.Date;
            var finJour = debutJour.AddDays(1);
            query = query.Where(s => s.Debut < finJour && s.Fin >= debutJour);
        }

        var sessions = await query
            .OrderBy(s => s.Debut)
            .ToListAsync();

        var vm = new SessionIndexViewModel
        {
            Recherche = recherche,
            ConferenceId = conferenceId,
            SalleId = salleId,
            DateFiltre = dateFiltre,
            ConferencesDisponibles = await GetConferencesSelectListAsync(conferenceId),
            SallesDisponibles = await GetSallesSelectListAsync(salleId),
            Sessions = sessions
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var session = await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Conference)
            .Include(s => s.Salle)
            .Include(s => s.Intervenants)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
        {
            return NotFound();
        }

        return View(session);
    }

    public async Task<IActionResult> Create(int? conferenceId)
    {
        var model = new SessionFormViewModel
        {
            Debut = DateTime.Today.AddDays(7).AddHours(9),
            Fin = DateTime.Today.AddDays(7).AddHours(10),
            ConferenceId = conferenceId ?? 0
        };

        if (conferenceId.HasValue)
        {
            var conf = await _context.Conferences.AsNoTracking().FirstOrDefaultAsync(c => c.Id == conferenceId.Value);
            if (conf != null)
            {
                model.Debut = conf.DateDebut;
                model.Fin = conf.DateDebut.AddHours(1) <= conf.DateFin
                    ? conf.DateDebut.AddHours(1)
                    : conf.DateFin;
            }
        }

        await ChargerListesFormulaireAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SessionFormViewModel model)
    {
        await ValiderReglesMetierAsync(model);

        if (!ModelState.IsValid)
        {
            await ChargerListesFormulaireAsync(model);
            return View(model);
        }

        var intervenants = await ChargerIntervenantsSelectionnesAsync(model.IntervenantIds);

        var session = new Session
        {
            Titre = model.Titre.Trim(),
            Description = model.Description.Trim(),
            Debut = model.Debut,
            Fin = model.Fin,
            ConferenceId = model.ConferenceId,
            SalleId = model.SalleId,
            Intervenants = intervenants
        };

        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "La session a été créée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var session = await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Intervenants)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
        {
            return NotFound();
        }

        var model = new SessionFormViewModel
        {
            Id = session.Id,
            Titre = session.Titre,
            Description = session.Description,
            Debut = session.Debut,
            Fin = session.Fin,
            ConferenceId = session.ConferenceId,
            SalleId = session.SalleId,
            IntervenantIds = session.Intervenants.Select(i => i.Id).ToList()
        };

        await ChargerListesFormulaireAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SessionFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var session = await _context.Sessions
            .Include(s => s.Intervenants)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
        {
            return NotFound();
        }

        await ValiderReglesMetierAsync(model);

        if (!ModelState.IsValid)
        {
            await ChargerListesFormulaireAsync(model);
            return View(model);
        }

        session.Titre = model.Titre.Trim();
        session.Description = model.Description.Trim();
        session.Debut = model.Debut;
        session.Fin = model.Fin;
        session.ConferenceId = model.ConferenceId;
        session.SalleId = model.SalleId;

        session.Intervenants.Clear();
        var intervenants = await ChargerIntervenantsSelectionnesAsync(model.IntervenantIds);
        foreach (var intervenant in intervenants)
        {
            session.Intervenants.Add(intervenant);
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "La session a été modifiée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var session = await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Conference)
            .Include(s => s.Salle)
            .Include(s => s.Intervenants)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
        {
            return NotFound();
        }

        return View(session);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var session = await _context.Sessions
            .Include(s => s.Conference)
            .Include(s => s.Salle)
            .Include(s => s.Intervenants)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
        {
            return NotFound();
        }

        try
        {
            session.Intervenants.Clear();
            _context.Sessions.Remove(session);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "La session a été supprimée avec succès.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Impossible de supprimer cette session en raison d'une contrainte en base de données.");
            return View("Delete", session);
        }
    }

    private async Task ValiderReglesMetierAsync(SessionFormViewModel model)
    {
        var conference = await _context.Conferences
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == model.ConferenceId);

        if (conference == null)
        {
            ModelState.AddModelError(nameof(model.ConferenceId), "La conférence sélectionnée est introuvable.");
        }
        else
        {
            if (model.Debut < conference.DateDebut)
            {
                ModelState.AddModelError(
                    nameof(model.Debut),
                    $"Le début de la session doit être compris dans les dates de la conférence (à partir du {conference.DateDebut:dd/MM/yyyy HH:mm}).");
            }

            if (model.Fin > conference.DateFin)
            {
                ModelState.AddModelError(
                    nameof(model.Fin),
                    $"La fin de la session doit être comprise dans les dates de la conférence (jusqu'au {conference.DateFin:dd/MM/yyyy HH:mm}).");
            }
        }

        bool salleExiste = await _context.Salles.AsNoTracking().AnyAsync(s => s.Id == model.SalleId);
        if (!salleExiste)
        {
            ModelState.AddModelError(nameof(model.SalleId), "La salle sélectionnée est introuvable.");
            return;
        }

        if (model.Fin > model.Debut)
        {
            var sessionEnConflit = await _context.Sessions
                .AsNoTracking()
                .Where(s => s.SalleId == model.SalleId
                            && s.Id != model.Id
                            && s.Debut < model.Fin
                            && s.Fin > model.Debut)
                .OrderBy(s => s.Debut)
                .FirstOrDefaultAsync();

            if (sessionEnConflit != null)
            {
                ModelState.AddModelError(
                    nameof(model.SalleId),
                    $"Chevauchement détecté dans cette salle avec la session « {sessionEnConflit.Titre} » ({sessionEnConflit.Debut:dd/MM/yyyy HH:mm} - {sessionEnConflit.Fin:dd/MM/yyyy HH:mm}).");
            }

            if (model.IntervenantIds != null && model.IntervenantIds.Any())
            {
                var intervenantsEnConflit = await _context.Intervenants
                    .AsNoTracking()
                    .Where(i => model.IntervenantIds.Contains(i.Id))
                    .Select(i => new
                    {
                        IntervenantNom = i.Prenom + " " + i.Nom,
                        SessionEnConflit = i.Sessions
                            .Where(s => s.Id != model.Id && s.Debut < model.Fin && s.Fin > model.Debut)
                            .OrderBy(s => s.Debut)
                            .Select(s => new { s.Titre, s.Debut, s.Fin })
                            .FirstOrDefault()
                    })
                    .Where(x => x.SessionEnConflit != null)
                    .ToListAsync();

                foreach (var item in intervenantsEnConflit)
                {
                    ModelState.AddModelError(
                        nameof(model.IntervenantIds),
                        $"Conflit d'horaire : {item.IntervenantNom} intervient déjà dans la session simultanée « {item.SessionEnConflit!.Titre} » ({item.SessionEnConflit.Debut:dd/MM/yyyy HH:mm} - {item.SessionEnConflit.Fin:dd/MM/yyyy HH:mm}).");
                }
            }
        }
    }

    private async Task ChargerListesFormulaireAsync(SessionFormViewModel model)
    {
        model.ConferencesDisponibles = await GetConferencesSelectListAsync(model.ConferenceId);
        model.SallesDisponibles = await GetSallesSelectListAsync(model.SalleId);
        model.IntervenantsDisponibles = await _context.Intervenants
            .AsNoTracking()
            .OrderBy(i => i.Nom)
            .ThenBy(i => i.Prenom)
            .Select(i => new SelectListItem(
                $"{i.Prenom} {i.Nom} ({i.Etablissement})",
                i.Id.ToString(),
                model.IntervenantIds.Contains(i.Id)))
            .ToListAsync();
    }

    private async Task<List<SelectListItem>> GetConferencesSelectListAsync(int? selectedId = null)
    {
        return await _context.Conferences
            .AsNoTracking()
            .OrderBy(c => c.DateDebut)
            .ThenBy(c => c.Titre)
            .Select(c => new SelectListItem(
                $"{c.Titre} ({c.DateDebut:dd/MM/yyyy HH:mm} - {c.DateFin:dd/MM/yyyy HH:mm})",
                c.Id.ToString(),
                selectedId.HasValue && c.Id == selectedId.Value))
            .ToListAsync();
    }

    private async Task<List<SelectListItem>> GetSallesSelectListAsync(int? selectedId = null)
    {
        return await _context.Salles
            .AsNoTracking()
            .OrderBy(s => s.Nom)
            .Select(s => new SelectListItem(
                $"{s.Nom} - {s.Emplacement} ({s.Capacite} places)",
                s.Id.ToString(),
                selectedId.HasValue && s.Id == selectedId.Value))
            .ToListAsync();
    }

    private async Task<List<Intervenant>> ChargerIntervenantsSelectionnesAsync(List<int>? intervenantIds)
    {
        if (intervenantIds == null || !intervenantIds.Any())
        {
            return new List<Intervenant>();
        }

        return await _context.Intervenants
            .Where(i => intervenantIds.Contains(i.Id))
            .ToListAsync();
    }
}
