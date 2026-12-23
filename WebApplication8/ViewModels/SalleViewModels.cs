using System.ComponentModel.DataAnnotations;

namespace WebApplication8.ViewModels;

public class SalleFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom de la salle est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le nom de la salle ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "La capacité est obligatoire.")]
    [Range(1, 100000, ErrorMessage = "La capacité doit être comprise entre 1 et 100 000.")]
    [Display(Name = "Capacité")]
    public int Capacite { get; set; }

    [Required(ErrorMessage = "L'emplacement est obligatoire.")]
    [StringLength(100, ErrorMessage = "L'emplacement ne peut pas dépasser 100 caractères.")]
    [Display(Name = "Emplacement")]
    public string Emplacement { get; set; } = string.Empty;
}

public class SalleListeItemViewModel
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public int Capacite { get; set; }
    public string Emplacement { get; set; } = string.Empty;
    public int NbSessions { get; set; }
}

public class SalleIndexViewModel
{
    public string? Recherche { get; set; }
    public List<SalleListeItemViewModel> Salles { get; set; } = new();
}
