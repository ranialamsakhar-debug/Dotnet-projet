using WebApplication8.Models;

namespace WebApplication8.ViewModels;

public class AttestationListeItemViewModel
{
    public Inscription Inscription { get; set; } = null!;
    public bool EstConfirmee { get; set; }
    public bool EstPresent { get; set; }
    public bool EstConferenceTerminee { get; set; }
    public bool EstEligible => EstConfirmee && EstPresent && EstConferenceTerminee;
    public Attestation? Attestation { get; set; }
}

public class MesAttestationsViewModel
{
    public List<AttestationListeItemViewModel> Elements { get; set; } = new();
}
