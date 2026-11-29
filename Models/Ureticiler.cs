using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Ureticiler
{
    public int UreticiId { get; set; }

    public int KullaniciId { get; set; }

    public string MagazaAdi { get; set; } = null!;

    public string? Aciklama { get; set; }

    public bool OnayliMi { get; set; }

    public virtual Kullanicilar Kullanici { get; set; } = null!;

    public virtual ICollection<Urunler> Urunlers { get; set; } = new List<Urunler>();
}
