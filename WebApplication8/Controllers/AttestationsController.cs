using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using WebApplication8.Models;
using WebApplication8.ViewModels;

namespace WebApplication8.Controllers;

[Authorize(Roles = "Participant")]
public class AttestationsController : Controller
{
    private readonly ConferencesContext _context;
    private readonly IWebHostEnvironment _environment;

    public AttestationsController(ConferencesContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<IActionResult> Index()
    {
        var userId = await ResoudreUtilisateurConnecteIdAsync();
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var inscriptions = await _context.Inscriptions
            .AsNoTracking()
            .Include(i => i.Conference)
            .Include(i => i.Attestation)
            .Where(i => i.UserId == userId && i.Statut != (int)StatutInscription.Annulee)
            .OrderByDescending(i => i.Conference.DateFin)
            .ToListAsync();

        var elements = inscriptions.Select(i => new AttestationListeItemViewModel
        {
            Inscription = i,
            EstConfirmee = i.Statut == (int)StatutInscription.Confirmee,
            EstPresent = i.EstPresent,
            EstConferenceTerminee = i.Conference.Statut == (int)StatutConference.Terminee,
            Attestation = i.Attestation
        }).ToList();

        return View(new MesAttestationsViewModel
        {
            Elements = elements
        });
    }

    public async Task<IActionResult> Telecharger(int inscriptionId)
    {
        var userId = await ResoudreUtilisateurConnecteIdAsync();
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var inscription = await _context.Inscriptions
            .Include(i => i.Conference)
            .Include(i => i.User)
            .Include(i => i.Attestation)
            .FirstOrDefaultAsync(i => i.Id == inscriptionId);

        if (inscription == null)
        {
            return NotFound();
        }

        if (inscription.UserId != userId)
        {
            return Forbid();
        }

        if (inscription.Statut != (int)StatutInscription.Confirmee)
        {
            TempData["ErrorMessage"] = "Téléchargement impossible : votre inscription doit être confirmée.";
            return RedirectToAction(nameof(Index));
        }

        if (!inscription.EstPresent)
        {
            TempData["ErrorMessage"] = "Téléchargement impossible : votre présence à la conférence doit être validée.";
            return RedirectToAction(nameof(Index));
        }

        if (inscription.Conference.Statut != (int)StatutConference.Terminee)
        {
            TempData["ErrorMessage"] = "Téléchargement impossible : l'attestation n'est disponible qu'une fois la conférence terminée.";
            return RedirectToAction(nameof(Index));
        }

        var attestation = inscription.Attestation;
        if (attestation == null)
        {
            var numeroUnique = await GenererNumeroUniqueAsync();
            attestation = new Attestation
            {
                InscriptionId = inscription.Id,
                Numero = numeroUnique,
                DateGeneration = DateTime.Now
            };

            _context.Attestations.Add(attestation);
            await _context.SaveChangesAsync();
        }

        byte[] pdfBytes = GenererPdfAttestation(attestation, inscription, _environment.WebRootPath);
        return File(pdfBytes, "application/pdf", $"Attestation_{attestation.Numero}.pdf");
    }

    private async Task<string> GenererNumeroUniqueAsync()
    {
        for (int tentative = 0; tentative < 10; tentative++)
        {
            var suffixe = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
            var numero = $"ATT-{DateTime.UtcNow:yyyyMMdd}-{suffixe}";
            bool existeDeja = await _context.Attestations.AsNoTracking().AnyAsync(a => a.Numero == numero);
            if (!existeDeja)
            {
                return numero;
            }
        }

        return $"ATT-{Guid.NewGuid().ToString("N")[..24].ToUpperInvariant()}";
    }

    private static byte[] GenererPdfAttestation(Attestation attestation, Inscription inscription, string? webRootPath)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        byte[]? logoBytes = null;
        if (!string.IsNullOrWhiteSpace(webRootPath))
        {
            var logoPath = Path.Combine(webRootPath, "images", "logo.png");
            if (System.IO.File.Exists(logoPath))
            {
                logoBytes = System.IO.File.ReadAllBytes(logoPath);
            }
        }

        var cultureFr = CultureInfo.GetCultureInfo("fr-FR");
        var participantNom = $"{inscription.User.Prenom} {inscription.User.Nom}".Trim();
        if (string.IsNullOrWhiteSpace(participantNom))
        {
            participantNom = inscription.User.Email ?? inscription.User.UserName ?? "Participant";
        }

        var conference = inscription.Conference;
        var dateGenerationFr = attestation.DateGeneration.ToString("dd MMMM yyyy", cultureFr);
        var dateDebutFr = conference.DateDebut.ToString("dd MMMM yyyy", cultureFr);
        var dateFinFr = conference.DateFin.ToString("dd MMMM yyyy", cultureFr);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(12).FontColor(Colors.Grey.Darken4));

                page.Content()
                    .Border(3)
                    .BorderColor(Colors.Blue.Darken3)
                    .Padding(8)
                    .Border(1)
                    .BorderColor(Colors.Blue.Lighten1)
                    .Padding(28)
                    .Column(col =>
                    {
                        col.Spacing(14);

                        col.Item().Row(row =>
                        {
                            if (logoBytes != null)
                            {
                                row.ConstantItem(52).PaddingRight(10).Height(42).Image(logoBytes).FitArea();
                            }

                            row.RelativeItem().AlignMiddle().Text("GESTION DE CONFÉRENCES ET SÉMINAIRES")
                                .FontSize(11)
                                .SemiBold()
                                .FontColor(Colors.Blue.Darken2);

                            row.ConstantItem(220).AlignMiddle().AlignRight().Text($"Attestation N° {attestation.Numero}")
                                .FontSize(11)
                                .SemiBold()
                                .FontColor(Colors.Grey.Darken2);
                        });

                        col.Item().PaddingTop(10).AlignCenter().Text("ATTESTATION DE PARTICIPATION")
                            .FontSize(26)
                            .Bold()
                            .FontColor(Colors.Blue.Darken4);

                        col.Item().AlignCenter().LineHorizontal(2).LineColor(Colors.Blue.Darken2);

                        col.Item().PaddingTop(12).AlignCenter().Text("L'organisation certifie que")
                            .FontSize(14)
                            .Italic();

                        col.Item().AlignCenter().Text(participantNom)
                            .FontSize(22)
                            .Bold()
                            .FontColor(Colors.Black);

                        if (!string.IsNullOrWhiteSpace(inscription.User.Email))
                        {
                            col.Item().AlignCenter().Text($"({inscription.User.Email})")
                                .FontSize(11)
                                .FontColor(Colors.Grey.Darken1);
                        }

                        col.Item().PaddingTop(6).AlignCenter().Text("a effectivement participé à la conférence :")
                            .FontSize(14);

                        col.Item().AlignCenter().Text($"« {conference.Titre} »")
                            .FontSize(18)
                            .Bold()
                            .FontColor(Colors.Blue.Darken3);

                        col.Item().AlignCenter().Text($"Thème : {conference.Theme}  |  Lieu : {conference.Lieu}")
                            .FontSize(12)
                            .FontColor(Colors.Grey.Darken2);

                        col.Item().AlignCenter().Text($"Organisée du {dateDebutFr} au {dateFinFr}")
                            .FontSize(12)
                            .FontColor(Colors.Grey.Darken2);

                        col.Item().PaddingTop(28).Row(row =>
                        {
                            row.RelativeItem().Column(left =>
                            {
                                left.Item().Text($"Délivrée le {dateGenerationFr}")
                                    .FontSize(11)
                                    .FontColor(Colors.Grey.Darken2);
                                left.Item().Text($"Référence unique : {attestation.Numero}")
                                    .FontSize(10)
                                    .FontColor(Colors.Grey.Medium);
                            });

                            row.ConstantItem(220).AlignRight().Column(right =>
                            {
                                right.Item().AlignCenter().Text("La Direction de l'événement")
                                    .FontSize(11)
                                    .SemiBold();
                                right.Item().PaddingTop(18).AlignCenter().Text("________________________")
                                    .FontColor(Colors.Grey.Darken1);
                            });
                        });
                    });
            });
        }).GeneratePdf();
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
