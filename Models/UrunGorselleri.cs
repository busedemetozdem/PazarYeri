using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class UrunGorselleri
{
    public int GorselId { get; set; }

    public int UrunId { get; set; }

    public string Url { get; set; } = null!;

    public bool AnaGorselMi { get; set; }

    public virtual Urunler Urun { get; set; } = null!;
}
