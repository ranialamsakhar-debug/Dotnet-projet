using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

public class ConferencesController : Controller
{
    private readonly ConferencesContext _context;

    public ConferencesController(ConferencesContext context)
    {
        _context = context;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? rechercheTitre, string? theme, DateTime? dateFiltre, int? statut)
    {
        bool estAdmin = User.IsInRole("Admin");

        var baseQuery = _context.Conferences
            .AsNoTracking()
            .Include(c => c.Inscriptions)
            .AsQueryable();
        if (!estAdmin)
        {
            baseQuery = baseQuery.Where(c => c.Statut != (int)StatutConference.Brouillon);
        }

        var themesDisponibles = await baseQuery
            .Select(c => c.Theme)
            .Distinct()
            .OrderBy(t => t)
            .Select(t => new SelectListItem(t, t, t == theme))
            .ToListAsync();

        var query = baseQuery;

        if (!string.IsNullOrWhiteSpace(rechercheTitre))
        {
            var terme = rechercheTitre.Trim();
            query = query.Where(c => c.Titre.Contains(terme));
        }

        if (!string.IsNullOrWhiteSpace(theme))
        {
            query = query.Where(c => c.Theme == theme);
        }

        if (dateFiltre.HasValue)
        {
            var debutJour = dateFiltre.Value.Date;
            var finJour = debutJour.AddDays(1);
            query = query.Where(c => c.DateDebut < finJour && c.DateFin >= debutJour);
        }

        if (statut.HasValue)
        {
            query = query.Where(c => c.Statut == statut.Value);
        }

        var conferences = await query
            .OrderBy(c => c.DateDebut)
            .ToListAsync();

        var statutsDisponibles = StatutConferenceHelper.GetStatutsPourFiltre(estAdmin);
        foreach (var item in statutsDisponibles)
        {
            item.Selected = statut.HasValue && item.Value == statut.Value.ToString();
        }

        var vm = new ConferenceIndexViewModel
        {
            RechercheTitre = rechercheTitre,
            Theme = theme,
            DateFiltre = dateFiltre,
            Statut = statut,
            EstAdmin = estAdmin,
            ThemesDisponibles = themesDisponibles,
            StatutsDisponibles = statutsDisponibles,
            Conferences = conferences
        };

        return View(vm);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var conference = await _context.Conferences
            .AsNoTracking()
            .Include(c => c.Sessions.OrderBy(s => s.Debut))
                .ThenInclude(s => s.Salle)
            .Include(c => c.Inscriptions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (conference == null)
        {
            return NotFound();
        }

        if (conference.Statut == (int)StatutConference.Brouillon && !User.IsInRole("Admin"))
        {
            return NotFound();
        }

        return View(conference);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        var model = new ConferenceFormViewModel
        {
            DateDebut = DateTime.Today.AddDays(7).AddHours(9),
            DateFin = DateTime.Today.AddDays(7).AddHours(17),
            CapaciteMax = 100,
            Statut = StatutConference.Brouillon
        };

        ViewBag.StatutsDisponibles = StatutConferenceHelper.GetStatutsPourCreation();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(ConferenceFormViewModel model)
    {
        if (model.Statut != StatutConference.Brouillon && model.Statut != StatutConference.Publiee)
        {
            ModelState.AddModelError(
                nameof(model.Statut),
                "À la création, une conférence doit avoir le statut « Brouillon » ou « Publiée ».");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.StatutsDisponibles = StatutConferenceHelper.GetStatutsPourCreation();
            return View(model);
        }

        var conference = new Conference
        {
            Titre = model.Titre.Trim(),
            Theme = model.Theme.Trim(),
            Description = model.Description.Trim(),
            DateDebut = model.DateDebut,
            DateFin = model.DateFin,
            Lieu = model.Lieu.Trim(),
            CapaciteMax = model.CapaciteMax,
            Statut = (int)model.Statut
        };

        _context.Conferences.Add(conference);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "La conférence a été créée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var conference = await _context.Conferences.FindAsync(id);
        if (conference == null)
        {
            return NotFound();
        }

        var statutActuel = (StatutConference)conference.Statut;

        var model = new ConferenceFormViewModel
        {
            Id = conference.Id,
            Titre = conference.Titre,
            Theme = conference.Theme,
            Description = conference.Description,
            DateDebut = conference.DateDebut,
            DateFin = conference.DateFin,
            Lieu = conference.Lieu,
            CapaciteMax = conference.CapaciteMax,
            Statut = statutActuel
        };

        ViewBag.StatutActuel = statutActuel;
        ViewBag.StatutsDisponibles = StatutConferenceHelper.GetStatutsPourEdition(statutActuel);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, ConferenceFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var conference = await _context.Conferences.FindAsync(id);
        if (conference == null)
        {
            return NotFound();
        }

        var statutActuel = (StatutConference)conference.Statut;

        if (!Enum.IsDefined(typeof(StatutConference), model.Statut))
        {
            ModelState.AddModelError(nameof(model.Statut), "Le statut sélectionné est invalide.");
        }
        else if (!StatutConferenceHelper.EstTransitionValide(statutActuel, model.Statut))
        {
            ModelState.AddModelError(
                nameof(model.Statut),
                StatutConferenceHelper.GetMessageErreurTransition(statutActuel, model.Statut));
        }

        if (!ModelState.IsValid)
        {
            ViewBag.StatutActuel = statutActuel;
            ViewBag.StatutsDisponibles = StatutConferenceHelper.GetStatutsPourEdition(statutActuel);
            return View(model);
        }

        conference.Titre = model.Titre.Trim();
        conference.Theme = model.Theme.Trim();
        conference.Description = model.Description.Trim();
        conference.DateDebut = model.DateDebut;
        conference.DateFin = model.DateFin;
        conference.Lieu = model.Lieu.Trim();
        conference.CapaciteMax = model.CapaciteMax;
        conference.Statut = (int)model.Statut;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "La conférence a été modifiée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangerStatut(int id, StatutConference nouveauStatut)
    {
        var conference = await _context.Conferences.FindAsync(id);
        if (conference == null)
        {
            return NotFound();
        }

        var statutActuel = (StatutConference)conference.Statut;
        if (!Enum.IsDefined(typeof(StatutConference), nouveauStatut) ||
            !StatutConferenceHelper.EstTransitionValide(statutActuel, nouveauStatut))
        {
            TempData["ErrorMessage"] = StatutConferenceHelper.GetMessageErreurTransition(statutActuel, nouveauStatut);
            return RedirectToAction(nameof(Details), new { id });
        }

        conference.Statut = (int)nouveauStatut;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Le statut de la conférence est maintenant « {StatutConferenceHelper.GetLibelle(nouveauStatut)} ».";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var conference = await _context.Conferences
            .AsNoTracking()
            .Include(c => c.Sessions)
            .Include(c => c.Inscriptions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (conference == null)
        {
            return NotFound();
        }

        return View(conference);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var conference = await _context.Conferences
            .Include(c => c.Sessions)
            .Include(c => c.Inscriptions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (conference == null)
        {
            return NotFound();
        }

        try
        {
            _context.Conferences.Remove(conference);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "La conférence a été supprimée avec succès.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Impossible de supprimer cette conférence car elle est liée à des sessions ou des inscriptions existantes.");
            return View("Delete", conference);
        }
    }
}
