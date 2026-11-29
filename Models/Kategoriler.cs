using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Kategoriler
{
    public int KategoriId { get; set; }

    public string Ad { get; set; } = null!;

    public int? UstKategoriId { get; set; }

    public virtual ICollection<Kategoriler> InverseUstKategori { get; set; } = new List<Kategoriler>();

    public virtual ICollection<Urunler> Urunlers { get; set; } = new List<Urunler>();

    public virtual Kategoriler? UstKategori { get; set; }
}
