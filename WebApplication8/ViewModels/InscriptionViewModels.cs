using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication8.Models;

namespace WebApplication8.ViewModels;

public enum StatutInscription
{
    [Display(Name = "En attente")]
    EnAttente = 0,

    [Display(Name = "Confirmée")]
    Confirmee = 1,

    [Display(Name = "Annulée")]
    Annulee = 2
}

public static class StatutInscriptionHelper
{
    public static string GetLibelle(int statut)
    {
        return (StatutInscription)statut switch
        {
            StatutInscription.EnAttente => "En attente",
            StatutInscription.Confirmee => "Confirmée",
            StatutInscription.Annulee => "Annulée",
            _ => "Inconnu"
        };
    }

    public static string GetLibelle(StatutInscription statut) => GetLibelle((int)statut);

    public static string GetBadgeClass(int statut)
    {
        return (StatutInscription)statut switch
        {
            StatutInscription.EnAttente => "bg-warning text-dark",
            StatutInscription.Confirmee => "bg-success",
            StatutInscription.Annulee => "bg-danger",
            _ => "bg-secondary"
        };
    }

    public static bool EstTransitionValide(StatutInscription actuel, StatutInscription cible)
    {
        if (actuel == cible)
        {
            return false;
        }

        return actuel switch
        {
            StatutInscription.EnAttente => cible is StatutInscription.Confirmee or StatutInscription.Annulee,
            StatutInscription.Confirmee => cible == StatutInscription.Annulee,
            StatutInscription.Annulee => false,
            _ => false
        };
    }

    public static string GetMessageErreurTransition(StatutInscription actuel, StatutInscription cible)
    {
        return actuel switch
        {
            StatutInscription.EnAttente =>
                $"Transition invalide : depuis « En attente », l'inscription ne peut passer qu'à « Confirmée » ou « Annulée » (demandé : « {GetLibelle(cible)} »).",
            StatutInscription.Confirmee =>
                $"Transition invalide : une inscription « Confirmée » ne peut passer qu'à « Annulée » (demandé : « {GetLibelle(cible)} »).",
            StatutInscription.Annulee =>
                "Une inscription « Annulée » ne peut plus changer de statut.",
            _ => "Transition de statut d'inscription non autorisée."
        };
    }

    public static List<SelectListItem> GetStatutsPourFiltre(int? selected = null)
    {
        return Enum.GetValues<StatutInscription>()
            .Select(s => new SelectListItem(
                GetLibelle(s),
                ((int)s).ToString(),
                selected.HasValue && (int)s == selected.Value))
            .ToList();
    }
}

public class InscriptionAdminIndexViewModel
{
    public string? Recherche { get; set; }
    public int? ConferenceId { get; set; }
    public int? Statut { get; set; }
    public bool? EstPresent { get; set; }

    public List<SelectListItem> ConferencesDisponibles { get; set; } = new();
    public List<SelectListItem> StatutsDisponibles { get; set; } = new();
    public List<Inscription> Inscriptions { get; set; } = new();
}

public class MesInscriptionsItemViewModel
{
    public Inscription Inscription { get; set; } = null!;
    public int PlacesRestantes { get; set; }
    public bool PeutAnnuler { get; set; }
    public bool PeutTelechargerAttestation { get; set; }
}

public class ConferenceOuverteItemViewModel
{
    public Conference Conference { get; set; } = null!;
    public int PlacesRestantes { get; set; }
    public bool DejaInscrit { get; set; }
}

public class MesInscriptionsViewModel
{
    public List<MesInscriptionsItemViewModel> Inscriptions { get; set; } = new();
    public List<ConferenceOuverteItemViewModel> ConferencesPubliees { get; set; } = new();
}
