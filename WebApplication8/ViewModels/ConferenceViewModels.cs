using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication8.Models;

namespace WebApplication8.ViewModels;

public enum StatutConference
{
    [Display(Name = "Brouillon")]
    Brouillon = 0,

    [Display(Name = "Publiée")]
    Publiee = 1,

    [Display(Name = "Terminée")]
    Terminee = 2,

    [Display(Name = "Annulée")]
    Annulee = 3
}

public static class StatutConferenceHelper
{
    public static string GetLibelle(int statut)
    {
        return (StatutConference)statut switch
        {
            StatutConference.Brouillon => "Brouillon",
            StatutConference.Publiee => "Publiée",
            StatutConference.Terminee => "Terminée",
            StatutConference.Annulee => "Annulée",
            _ => "Inconnu"
        };
    }

    public static string GetLibelle(StatutConference statut) => GetLibelle((int)statut);

    public static string GetBadgeClass(int statut)
    {
        return (StatutConference)statut switch
        {
            StatutConference.Brouillon => "bg-secondary",
            StatutConference.Publiee => "bg-success",
            StatutConference.Terminee => "bg-primary",
            StatutConference.Annulee => "bg-danger",
            _ => "bg-dark"
        };
    }

    public static bool EstTransitionValide(StatutConference actuel, StatutConference cible)
    {
        if (actuel == cible)
        {
            return true;
        }

        return actuel switch
        {
            StatutConference.Brouillon => cible is StatutConference.Publiee or StatutConference.Annulee,
            StatutConference.Publiee => cible is StatutConference.Terminee or StatutConference.Annulee,
            StatutConference.Terminee => false,
            StatutConference.Annulee => false,
            _ => false
        };
    }

    public static string GetMessageErreurTransition(StatutConference actuel, StatutConference cible)
    {
        return actuel switch
        {
            StatutConference.Brouillon =>
                $"Transition invalide : depuis « Brouillon », vous pouvez uniquement passer à « Publiée » ou « Annulée » (demandé : « {GetLibelle(cible)} »).",
            StatutConference.Publiee =>
                $"Transition invalide : depuis « Publiée », vous pouvez uniquement passer à « Terminée » ou « Annulée » (demandé : « {GetLibelle(cible)} »).",
            StatutConference.Terminee =>
                "Une conférence au statut « Terminée » ne peut plus changer de statut.",
            StatutConference.Annulee =>
                "Une conférence au statut « Annulée » ne peut plus changer de statut.",
            _ => "Transition de statut non autorisée."
        };
    }

    public static List<SelectListItem> GetStatutsPourCreation()
    {
        return new List<SelectListItem>
        {
            new(GetLibelle(StatutConference.Brouillon), ((int)StatutConference.Brouillon).ToString()),
            new(GetLibelle(StatutConference.Publiee), ((int)StatutConference.Publiee).ToString())
        };
    }

    public static List<SelectListItem> GetStatutsPourEdition(StatutConference actuel)
    {
        var statuts = Enum.GetValues<StatutConference>()
            .Where(s => EstTransitionValide(actuel, s))
            .Select(s => new SelectListItem(GetLibelle(s), ((int)s).ToString(), s == actuel))
            .ToList();

        return statuts;
    }

    public static List<SelectListItem> GetStatutsPourFiltre(bool inclureBrouillon)
    {
        return Enum.GetValues<StatutConference>()
            .Where(s => inclureBrouillon || s != StatutConference.Brouillon)
            .Select(s => new SelectListItem(GetLibelle(s), ((int)s).ToString()))
            .ToList();
    }
}

public static class ConferenceMediaHelper
{
    public static string GetImagePathForTheme(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme))
        {
            return "/images/banniere.png";
        }

        var t = theme.Trim().ToLowerInvariant();
        if (t.Contains("ia") || t.Contains("intelligence") || t.Contains("data") || t.Contains("ml"))
        {
            return "/images/conf-ia.png";
        }

        if (t.Contains("cloud") || t.Contains("devops") || t.Contains("web") || t.Contains("syst"))
        {
            return "/images/conf-cloud.png";
        }

        if (t.Contains("sécur") || t.Contains("secur") || t.Contains("cyber") || t.Contains("réseau") || t.Contains("reseau"))
        {
            return "/images/conf-securite.png";
        }

        return "/images/banniere.png";
    }
}

public class ConferenceFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(150, ErrorMessage = "Le titre ne peut pas dépasser 150 caractères.")]
    [Display(Name = "Titre")]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le thème est obligatoire.")]
    [StringLength(80, ErrorMessage = "Le thème ne peut pas dépasser 80 caractères.")]
    [Display(Name = "Thème")]
    public string Theme { get; set; } = string.Empty;

    [Required(ErrorMessage = "La description est obligatoire.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date de début est obligatoire.")]
    [Display(Name = "Date de début")]
    [DataType(DataType.DateTime)]
    public DateTime DateDebut { get; set; }

    [Required(ErrorMessage = "La date de fin est obligatoire.")]
    [Display(Name = "Date de fin")]
    [DataType(DataType.DateTime)]
    public DateTime DateFin { get; set; }

    [Required(ErrorMessage = "Le lieu est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le lieu ne peut pas dépasser 100 caractères.")]
    [Display(Name = "Lieu")]
    public string Lieu { get; set; } = string.Empty;

    [Required(ErrorMessage = "La capacité maximale est obligatoire.")]
    [Range(1, 100000, ErrorMessage = "La capacité maximale doit être comprise entre 1 et 100 000.")]
    [Display(Name = "Capacité maximale")]
    public int CapaciteMax { get; set; }

    [Required(ErrorMessage = "Le statut est obligatoire.")]
    [Display(Name = "Statut")]
    public StatutConference Statut { get; set; } = StatutConference.Brouillon;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateFin <= DateDebut)
        {
            yield return new ValidationResult(
                "La date de fin doit être postérieure à la date de début.",
                new[] { nameof(DateFin) });
        }
    }
}

public class ConferenceIndexViewModel
{
    public string? RechercheTitre { get; set; }
    public string? Theme { get; set; }
    public DateTime? DateFiltre { get; set; }
    public int? Statut { get; set; }
    public bool EstAdmin { get; set; }
    public List<SelectListItem> ThemesDisponibles { get; set; } = new();
    public List<SelectListItem> StatutsDisponibles { get; set; } = new();
    public List<Conference> Conferences { get; set; } = new();
}
