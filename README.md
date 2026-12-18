# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** b241200014
* **Ad Soyad:** Nurefşan Aydın
* **Ders / Grup:** Web Programlama / A
* **GitHub:** https://github.com/nurefsanaydinn/veteriner-klinik-yonetim-sistemi

## 1. Proje Hakkında
Bu proje, ASP.NET Core MVC (.NET 10) kullanılarak geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Sistem; klinik çalışma saatlerini, sunulan hizmetleri (süre ve ücret bilgileriyle), veteriner hekimlerin uzmanlık alanları ve müsaitliklerini, evcil hayvanların aşı geçmişini ve randevu süreçlerini yönetir.

Ayrıca proje, yapay zekâ asistanlarının doğrudan uygulama işlevlerini çağırabilmesi için **Model Context Protocol (MCP)** sunucusu ve dış istemciler için **REST API** uç noktaları içerir.

## 2. Kullanılan Teknolojiler
* **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
* **Veritabanı & ORM:** SQL Server, Entity Framework Core (Code First, Migrations), LINQ
* **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Admin, Veteriner, Üye rolleri)
* **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore`
* **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript / jQuery

## 3. Roller ve Modüller
* **Admin:** Hizmet, veteriner, klinik çalışma saatleri, veteriner müsaitlikleri ve kullanıcı rollerini yönetir. Tüm randevuları görüntüler, onaylar, reddeder veya siler.
* **Veteriner:** Yalnızca kendisine atanan randevuları görüntüler; bekleyen randevuları onaylar/reddeder ve zamanı gelen onaylı randevuları muayene notu girerek tamamlar.
* **Üye (Hayvan Sahibi):** Birden fazla evcil hayvan kaydedebilir, aşı takibini yapabilir ve uygun saatlere randevu oluşturabilir. Yalnızca kendi hayvanlarına ve randevularına erişebilir.

## 4. Veritabanı Modeli (ER Diyagramı)
```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvanlar : "Sahip"
    AspNetUsers ||--o| Veterinerler : "KullaniciHesabi"
    EvcilHayvanlar ||--o{ AsiKayitlari : "AsiGecmisi"
    EvcilHayvanlar ||--o{ Randevular : "Randevular"
    Veterinerler ||--o{ Musaitlikler : "MusaitlikSaatleri"
    Veterinerler ||--o{ Randevular : "AtananRandevular"
    Veterinerler }o--o{ Hizmetler : "VerebildigiHizmetler"
    Hizmetler ||--o{ Randevular : "Hizmet"
```

## 5. REST API Uç Noktaları
Tüm API uçları `/api/klinik` altında toplanmıştır ve Entity yerine DTO döndürür.

| Metod | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/hizmetler?maksimumUcret=` | Herkese açık | Hizmetleri listeler, ücrete göre filtreler (`200`, `400`). |
| `GET` | `/api/klinik/hizmetler/{id}` | Herkese açık | Tekil hizmet detayını getirir (`200`, `404`). |
| `GET` | `/api/klinik/veterinerler?hizmetId=` | Herkese açık | Veterinerleri ve hizmetlerini listeler (`200`). |
| `GET` | `/api/klinik/randevular?durum=` | Admin, Veteriner, Üye | Rol kapsamındaki randevuları listeler (`200`, `401`). |
| `POST` | `/api/klinik/randevular` | Admin, Üye | Ortak `RandevuService` üzerinden yeni randevu oluşturur (`201`, `400`, `401`). |

### Örnek İstek ve Cevap (`GET /api/klinik/hizmetler`)
**İstek:**
```http
GET /api/klinik/hizmetler?maksimumUcret=1000
```
**Cevap (`200 OK`):**
```json
[
  {
    "id": 1,
    "ad": "Genel Muayene",
    "aciklama": "Klinik rutin sağlık kontrolü",
    "sureDakika": 30,
    "ucret": 500.00
  }
]
```

## 6. MCP (Model Context Protocol) Araçları
MCP sunucusu `/mcp` uç noktasında yetkilendirme ile korunmaktadır ve aşağıdaki 3 aracı sunar:

1. **`uygun_saatler(hizmetId, tarih)`**: Seçilen hizmet ve tarih (`yyyy-MM-dd`) için klinik çalışma saatleri, veteriner müsaitliği, hizmet süresi ve çakışma kurallarını kontrol ederek uygun saatleri listeler.
2. **`asi_takvimi(hayvanAdi)`**: Yetkili kullanıcının evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını listeler. Üye yalnızca kendi hayvanlarını sorgulayabilir.
3. **`randevu_olustur(evcilHayvanId, veterinerId, hizmetId, baslangicTarihi)`**: Veri yazan MCP aracıdır. Ortak `RandevuService` katmanını kullanarak "Bekliyor" durumunda randevu oluşturur.

## 7. Kurulum ve Çalıştırma
1. Depoyu klonlayın:
   ```bash
   git clone [https://github.com/nurefsanaydinn/veteriner-klinik-yonetim-sistemi.git](https://github.com/nurefsanaydinn/veteriner-klinik-yonetim-sistemi.git)
   cd veteriner-klinik-yonetim-sistemi/VeterinerKlinik
   ```
2. `appsettings.json` veya **User Secrets** üzerinden veritabanı bağlantı dizesini ve başlangıç Admin bilgilerini (`AdminSettings:Email`, `AdminSettings:Password`) yapılandırın.
3. Migration'ları uygulayın:
   ```bash
   dotnet ef database update
   ```
4. Uygulamayı çalıştırın:
   ```bash
   dotnet run
   ```

## 8. Ekran Görüntüleri

### Ana Sayfa
![Ana Sayfa](screenshots/anasayfa.png)

### Randevu Alma Ekranı
![Randevu Alma](screenshots/randevu-alma.png)

### Admin Paneli
![Admin Paneli](screenshots/admin-paneli.png)

### MCP Inspector - `uygun_saatler` Aracı Çağrısı
![MCP Inspector uygun_saatler](screenshots/mcp-uygun-saatler.png)