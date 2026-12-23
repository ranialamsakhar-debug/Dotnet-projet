using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

[Authorize(Roles = "Admin")]
public class SallesController : Controller
{
    private readonly ConferencesContext _context;

    public SallesController(ConferencesContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? recherche)
    {
        var query = _context.Salles.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim();
            query = query.Where(s => s.Nom.Contains(terme) || s.Emplacement.Contains(terme));
        }

        var salles = await query
            .OrderBy(s => s.Nom)
            .Select(s => new SalleListeItemViewModel
            {
                Id = s.Id,
                Nom = s.Nom,
                Capacite = s.Capacite,
                Emplacement = s.Emplacement,
                NbSessions = s.Sessions.Count
            })
            .ToListAsync();

        var vm = new SalleIndexViewModel
        {
            Recherche = recherche,
            Salles = salles
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var salle = await _context.Salles
            .AsNoTracking()
            .Include(s => s.Sessions.OrderBy(sess => sess.Debut))
                .ThenInclude(sess => sess.Conference)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (salle == null)
        {
            return NotFound();
        }

        return View(salle);
    }

    public IActionResult Create()
    {
        return View(new SalleFormViewModel { Capacite = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SalleFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var salle = new Salle
        {
            Nom = model.Nom.Trim(),
            Capacite = model.Capacite,
            Emplacement = model.Emplacement.Trim()
        };

        _context.Salles.Add(salle);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "La salle a été créée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var salle = await _context.Salles.FindAsync(id);
        if (salle == null)
        {
            return NotFound();
        }

        var model = new SalleFormViewModel
        {
            Id = salle.Id,
            Nom = salle.Nom,
            Capacite = salle.Capacite,
            Emplacement = salle.Emplacement
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SalleFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var salle = await _context.Salles.FindAsync(id);
        if (salle == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        salle.Nom = model.Nom.Trim();
        salle.Capacite = model.Capacite;
        salle.Emplacement = model.Emplacement.Trim();

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "La salle a été modifiée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var salle = await _context.Salles
            .AsNoTracking()
            .Include(s => s.Sessions.OrderBy(sess => sess.Debut))
                .ThenInclude(sess => sess.Conference)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (salle == null)
        {
            return NotFound();
        }

        return View(salle);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var salle = await _context.Salles
            .Include(s => s.Sessions.OrderBy(sess => sess.Debut))
                .ThenInclude(sess => sess.Conference)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (salle == null)
        {
            return NotFound();
        }

        if (salle.Sessions.Any())
        {
            ModelState.AddModelError(
                string.Empty,
                $"Suppression refusée : cette salle est utilisée par {salle.Sessions.Count} session(s).");
            return View("Delete", salle);
        }

        try
        {
            _context.Salles.Remove(salle);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "La salle a été supprimée avec succès.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Suppression refusée : cette salle est utilisée par une ou plusieurs sessions.");
            return View("Delete", salle);
        }
    }
}
