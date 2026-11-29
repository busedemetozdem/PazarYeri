using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Yorumlar
{
    public int YorumId { get; set; }

    public int UrunId { get; set; }

    public int KullaniciId { get; set; }

    public int Puan { get; set; }

    public string? Metin { get; set; }

    public DateTime Tarih { get; set; }

    public virtual Kullanicilar Kullanici { get; set; } = null!;

    public virtual Urunler Urun { get; set; } = null!;
}
