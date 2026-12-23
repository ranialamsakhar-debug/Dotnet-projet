using System;
using System.Collections.Generic;

namespace WebApplication8.Models;

public partial class Session
{
    public int Id { get; set; }

    public string Titre { get; set; } = null!;

    public string Description { get; set; } = null!;

    public DateTime Debut { get; set; }

    public DateTime Fin { get; set; }

    public int ConferenceId { get; set; }

    public int SalleId { get; set; }

    public virtual Conference Conference { get; set; } = null!;

    public virtual Salle Salle { get; set; } = null!;

    public virtual ICollection<Intervenant> Intervenants { get; set; } = new List<Intervenant>();
}
