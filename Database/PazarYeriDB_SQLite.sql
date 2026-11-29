-- BLM5227 Web Programlama Projesi
-- PazarYeriDB.sql dosyasının SQLite sürümü (Mac / DB Browser for SQLite için)
-- Tablolar, alanlar ve ilişkiler SQL Server sürümüyle aynıdır.
-- Çalıştırma: sqlite3 PazarYeri.db < PazarYeriDB_SQLite.sql
-- EF ile model üretme (Database First):
--   dotnet ef dbcontext scaffold "Data Source=PazarYeri.db" Microsoft.EntityFrameworkCore.Sqlite -o Models

PRAGMA foreign_keys = ON;

-- 1. Roller: Admin, Uretici, Tuketici
CREATE TABLE Roller (
    RolId INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad TEXT NOT NULL UNIQUE
);

-- 2. Kullanicilar: herkes (admin, üretici, tüketici) burada
CREATE TABLE Kullanicilar (
    KullaniciId INTEGER PRIMARY KEY AUTOINCREMENT,
    AdSoyad TEXT NOT NULL,
    Email TEXT NOT NULL UNIQUE,
    SifreHash TEXT NOT NULL,
    RolId INT NOT NULL REFERENCES Roller(RolId),
    AktifMi BOOLEAN NOT NULL DEFAULT 1,
    KayitTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 3. Ureticiler: satıcı firmanın mağaza bilgileri
CREATE TABLE Ureticiler (
    UreticiId INTEGER PRIMARY KEY AUTOINCREMENT,
    KullaniciId INTEGER NOT NULL UNIQUE REFERENCES Kullanicilar(KullaniciId),
    MagazaAdi TEXT NOT NULL,
    Aciklama TEXT,
    OnayliMi BOOLEAN NOT NULL DEFAULT 0   -- admin onaylayınca 1 olur
);

-- 4. Kategoriler (Elektronik > Telefon gibi)
CREATE TABLE Kategoriler (
    KategoriId INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad TEXT NOT NULL,
    UstKategoriId INTEGER NULL REFERENCES Kategoriler(KategoriId)
);

-- 5. Markalar
CREATE TABLE Markalar (
    MarkaId INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad TEXT NOT NULL UNIQUE
);

-- 6. Urunler: her ürünü bir üretici (satıcı) ekler
CREATE TABLE Urunler (
    UrunId INTEGER PRIMARY KEY AUTOINCREMENT,
    UreticiId INTEGER NOT NULL REFERENCES Ureticiler(UreticiId),
    KategoriId INTEGER NOT NULL REFERENCES Kategoriler(KategoriId),
    MarkaId INTEGER NOT NULL REFERENCES Markalar(MarkaId),
    Ad TEXT NOT NULL,
    Aciklama TEXT,
    Fiyat DECIMAL(10,2) NOT NULL,
    Stok INTEGER NOT NULL DEFAULT 0,
    AktifMi BOOLEAN NOT NULL DEFAULT 1,
    EklenmeTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 7. UrunGorselleri: bir ürünün birden çok fotoğrafı
CREATE TABLE UrunGorselleri (
    GorselId INTEGER PRIMARY KEY AUTOINCREMENT,
    UrunId INTEGER NOT NULL REFERENCES Urunler(UrunId),
    Url TEXT NOT NULL,
    AnaGorselMi BOOLEAN NOT NULL DEFAULT 0
);

-- 8. Adresler
CREATE TABLE Adresler (
    AdresId INTEGER PRIMARY KEY AUTOINCREMENT,
    KullaniciId INTEGER NOT NULL REFERENCES Kullanicilar(KullaniciId),
    Baslik TEXT,
    Il TEXT NOT NULL,
    Ilce TEXT NOT NULL,
    AcikAdres TEXT NOT NULL
);

-- 9. SepetUrunleri
CREATE TABLE SepetUrunleri (
    SepetUrunId INTEGER PRIMARY KEY AUTOINCREMENT,
    KullaniciId INTEGER NOT NULL REFERENCES Kullanicilar(KullaniciId),
    UrunId INTEGER NOT NULL REFERENCES Urunler(UrunId),
    Adet INTEGER NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Sepet UNIQUE (KullaniciId, UrunId)
);

-- 10. Siparisler: fişin üst kısmı
CREATE TABLE Siparisler (
    SiparisId INTEGER PRIMARY KEY AUTOINCREMENT,
    KullaniciId INTEGER NOT NULL REFERENCES Kullanicilar(KullaniciId),
    AdresId INTEGER NOT NULL REFERENCES Adresler(AdresId),
    SiparisTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ToplamTutar DECIMAL(10,2) NOT NULL
);

-- 11. SiparisDetaylari: fişin satırları (durum satıcı bazında)
CREATE TABLE SiparisDetaylari (
    SiparisDetayId INTEGER PRIMARY KEY AUTOINCREMENT,
    SiparisId INTEGER NOT NULL REFERENCES Siparisler(SiparisId),
    UrunId INTEGER NOT NULL REFERENCES Urunler(UrunId),
    Adet INTEGER NOT NULL,
    BirimFiyat DECIMAL(10,2) NOT NULL,
    Durum TEXT NOT NULL DEFAULT 'Hazırlanıyor'
);

-- 12. Favoriler
CREATE TABLE Favoriler (
    FavoriId INTEGER PRIMARY KEY AUTOINCREMENT,
    KullaniciId INTEGER NOT NULL REFERENCES Kullanicilar(KullaniciId),
    UrunId INTEGER NOT NULL REFERENCES Urunler(UrunId),
    EklenmeTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT UQ_Favori UNIQUE (KullaniciId, UrunId)
);

-- 13. Yorumlar: puan + yorum
CREATE TABLE Yorumlar (
    YorumId INTEGER PRIMARY KEY AUTOINCREMENT,
    UrunId INTEGER NOT NULL REFERENCES Urunler(UrunId),
    KullaniciId INTEGER NOT NULL REFERENCES Kullanicilar(KullaniciId),
    Puan INTEGER NOT NULL CHECK (Puan BETWEEN 1 AND 5),
    Metin TEXT,
    Tarih DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Başlangıç verileri
INSERT INTO Roller (Ad) VALUES ('Admin'), ('Uretici'), ('Tuketici');
INSERT INTO Kategoriler (Ad, UstKategoriId) VALUES ('Elektronik', NULL), ('Giyim', NULL), ('Ev & Yaşam', NULL);
INSERT INTO Kategoriler (Ad, UstKategoriId) VALUES ('Telefon', 1), ('Kadın Giyim', 2), ('Mutfak', 3);
INSERT INTO Markalar (Ad) VALUES ('Samsung'), ('Apple'), ('Koton'), ('Karaca');
