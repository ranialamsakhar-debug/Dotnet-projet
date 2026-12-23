using System;
using System.Collections.Generic;

namespace WebApplication8.Models;

public partial class Conference
{
    public int Id { get; set; }

    public string Titre { get; set; } = null!;

    public string Theme { get; set; } = null!;

    public string Description { get; set; } = null!;

    public DateTime DateDebut { get; set; }

    public DateTime DateFin { get; set; }

    public string Lieu { get; set; } = null!;

    public int CapaciteMax { get; set; }

    public int Statut { get; set; }

    public virtual ICollection<Inscription> Inscriptions { get; set; } = new List<Inscription>();

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();
}
