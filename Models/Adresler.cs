using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Adresler
{
    public int AdresId { get; set; }

    public int KullaniciId { get; set; }

    public string? Baslik { get; set; }

    public string Il { get; set; } = null!;

    public string Ilce { get; set; } = null!;

    public string AcikAdres { get; set; } = null!;

    public virtual Kullanicilar Kullanici { get; set; } = null!;

    public virtual ICollection<Siparisler> Siparislers { get; set; } = new List<Siparisler>();
}
