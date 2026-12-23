using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

[AllowAnonymous]
public class ProgrammeController : Controller
{
    private readonly ConferencesContext _context;

    public ProgrammeController(ConferencesContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? id, int? conferenceId, DateTime? jour, int? salleId, int? intervenantId)
    {
        int? cibleId = id ?? conferenceId;
        bool estAdmin = User.IsInRole("Admin");

        if (!cibleId.HasValue)
        {
            var conferencesQuery = _context.Conferences.AsNoTracking().AsQueryable();
            if (!estAdmin)
            {
                conferencesQuery = conferencesQuery.Where(c => c.Statut != (int)StatutConference.Brouillon);
            }

            var conferencesDisponibles = await conferencesQuery
                .OrderBy(c => c.DateDebut)
                .ToListAsync();

            return View(new ProgrammeConferenceViewModel
            {
                ConferencesDisponibles = conferencesDisponibles
            });
        }

        var conference = await _context.Conferences
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == cibleId.Value);

        if (conference == null)
        {
            return NotFound();
        }

        if (conference.Statut == (int)StatutConference.Brouillon && !estAdmin)
        {
            return NotFound();
        }

        var toutesLesSessions = await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Salle)
            .Include(s => s.Intervenants)
            .Where(s => s.ConferenceId == conference.Id)
            .OrderBy(s => s.Debut)
            .ThenBy(s => s.Fin)
            .ToListAsync();

        var cultureFr = CultureInfo.GetCultureInfo("fr-FR");

        var joursDisponibles = toutesLesSessions
            .Select(s => s.Debut.Date)
            .Distinct()
            .OrderBy(d => d)
            .Select(d =>
            {
                var libelle = d.ToString("dddd dd MMMM yyyy", cultureFr);
                libelle = char.ToUpper(libelle[0], cultureFr) + libelle[1..];
                return new SelectListItem(
                    libelle,
                    d.ToString("yyyy-MM-dd"),
                    jour.HasValue && d == jour.Value.Date);
            })
            .ToList();

        var sallesDisponibles = toutesLesSessions
            .Where(s => s.Salle != null)
            .Select(s => s.Salle)
            .DistinctBy(s => s.Id)
            .OrderBy(s => s.Nom)
            .Select(s => new SelectListItem(
                $"{s.Nom} ({s.Emplacement})",
                s.Id.ToString(),
                salleId.HasValue && s.Id == salleId.Value))
            .ToList();

        var intervenantsDisponibles = toutesLesSessions
            .SelectMany(s => s.Intervenants)
            .DistinctBy(i => i.Id)
            .OrderBy(i => i.Nom)
            .ThenBy(i => i.Prenom)
            .Select(i => new SelectListItem(
                $"{i.Prenom} {i.Nom} ({i.Etablissement})",
                i.Id.ToString(),
                intervenantId.HasValue && i.Id == intervenantId.Value))
            .ToList();

        IEnumerable<Session> sessionsFiltrees = toutesLesSessions;

        if (jour.HasValue)
        {
            var jourCible = jour.Value.Date;
            sessionsFiltrees = sessionsFiltrees.Where(s => s.Debut.Date == jourCible);
        }

        if (salleId.HasValue)
        {
            sessionsFiltrees = sessionsFiltrees.Where(s => s.SalleId == salleId.Value);
        }

        if (intervenantId.HasValue)
        {
            sessionsFiltrees = sessionsFiltrees.Where(s => s.Intervenants.Any(i => i.Id == intervenantId.Value));
        }

        var joursGroupes = sessionsFiltrees
            .GroupBy(s => s.Debut.Date)
            .OrderBy(g => g.Key)
            .Select(g => new ProgrammeJourViewModel
            {
                Jour = g.Key,
                Sessions = g
                    .OrderBy(s => s.Debut)
                    .ThenBy(s => s.Fin)
                    .Select(s => new ProgrammeSessionItemViewModel
                    {
                        Id = s.Id,
                        Titre = s.Titre,
                        Description = s.Description,
                        Debut = s.Debut,
                        Fin = s.Fin,
                        SalleNom = s.Salle?.Nom ?? "Non définie",
                        SalleEmplacement = s.Salle?.Emplacement ?? string.Empty,
                        Intervenants = s.Intervenants
                            .OrderBy(i => i.Nom)
                            .ThenBy(i => i.Prenom)
                            .Select(i => $"{i.Prenom} {i.Nom} ({i.Etablissement})")
                            .ToList()
                    })
                    .ToList()
            })
            .ToList();

        var vm = new ProgrammeConferenceViewModel
        {
            Conference = conference,
            Jour = jour,
            SalleId = salleId,
            IntervenantId = intervenantId,
            JoursDisponibles = joursDisponibles,
            SallesDisponibles = sallesDisponibles,
            IntervenantsDisponibles = intervenantsDisponibles,
            Jours = joursGroupes
        };

        return View(vm);
    }
}
