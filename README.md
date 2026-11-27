<div align="center">

# 📬 Mailora

**Identity tabanlı e-posta yönetim sistemi**

Kayıttan e-posta doğrulamaya, gelen kutusundan gerçek SMTP gönderimine kadar tam bir posta deneyimi. Mesajlar, kategoriler ve profil bilgileri tamamen veritabanından gelir.

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-5C2D91?logo=dotnet&logoColor=white)
![Identity](https://img.shields.io/badge/ASP.NET%20Core-Identity-8B7FD6)
![EF Core](https://img.shields.io/badge/EF%20Core-Code%20First-0A7EA4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-LocalDB-CC2927?logo=microsoftsqlserver&logoColor=white)
![MailKit](https://img.shields.io/badge/MailKit-SMTP-2E8B57)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)

*Murat Yücedağ Academy (.NET) case çalışması kapsamında geliştirilmiştir.*

<br>

<img width="1915" height="938" alt="Ekran görüntüsü 2026-11-27 234818" src="https://github.com/user-attachments/assets/56645248-386d-4e08-a3c9-a2af4f0f963c" />

</div>

<details>
<summary><b>📸 Daha fazla ekran görüntüsü</b></summary>
<br>

<table>
  <tr>
   <td><img width="1895" height="921" alt="Ekran görüntüsü 2026-11-27 234853" src="https://github.com/user-attachments/assets/12c9dfd9-6469-4cd7-9d06-29db197cc83f" /></td>
   <td><img width="1907" height="934" alt="Ekran görüntüsü 2026-11-27 234948" src="https://github.com/user-attachments/assets/34fb16df-2711-4f33-ab46-c766e0d3f727" /></td>
   <td><img width="1906" height="935" alt="Ekran görüntüsü 2026-11-27 235005" src="https://github.com/user-attachments/assets/7b693337-2ff0-40af-96bf-000ae629bd61" /></td>
   <td><img width="669" height="530" alt="Ekran görüntüsü 2026-11-27 235647" src="https://github.com/user-attachments/assets/b7f8b5f8-6e21-4381-b132-f21fc6026347" /></td>
  </tr>
  <tr>
    <td><img width="1402" height="921" alt="Ekran görüntüsü 2026-11-27 235217" src="https://github.com/user-attachments/assets/a95e5601-b990-40b0-93c6-bb032d7b38e8" /></td>
    <td><img width="1095" height="911" alt="Ekran görüntüsü 2026-11-27 235337" src="https://github.com/user-attachments/assets/53a3b808-29a3-433b-9560-2ebbf92320a7" /></td>
    <td><img width="731" height="858" alt="Ekran görüntüsü 2026-11-27 235532" src="https://github.com/user-attachments/assets/44470314-5852-4330-b688-790da5d73c72" /></td>
  </tr>  
</table>

</details>

---

## ✨ Proje Özeti

| Yüzey | Amaç |
| --- | --- |
| 🔐 **Kimlik** (`/Register`, `/Login`) | Kayıt, 6 haneli kodla e-posta doğrulama, giriş, şifre sıfırlama |
| 📥 **Posta kutusu** (`/Message/...`) | Gelen, gönderilen, yıldızlı, taslak ve çöp kutusu |
| 📊 **Dashboard** (`/Dashboard`) | Gerçek sayılar, son mesajlar, kategori dağılımı |
| 👤 **Profil** (`/Profile`) | Ad, soyad, fotoğraf ve şifre yönetimi |

```
Kullanıcı  →  Identity  →  SQL Server  →  Controller  →  Razor View
                              ↘  MailKit (SMTP)  →  Alıcının gerçek e-posta kutusu
```

Bir mesaj gönderildiğinde hem alıcının uygulama içi Gelen Kutusuna düşer hem de aynı anda SMTP ile gerçek e-posta olarak iletilir.

---

## 🧰 Teknolojiler

| Katman | Kullanılanlar |
| --- | --- |
| ⚙️ **Backend** | ASP.NET Core MVC, ASP.NET Core Identity, EF Core (Code First), ViewComponents, Dependency Injection, Data Annotations |
| 📧 **E-posta** | MailKit / MimeKit, Gmail SMTP (STARTTLS), User Secrets |
| 🎨 **Frontend** | Razor Views, Bootstrap 5, Bootstrap Icons, Vanilla JS, Mailora teması |
| 🛡️ **Güvenlik** | Antiforgery, HtmlSanitizer, Identity kilitleme, sahiplik denetimli sorgular |
| 🗄️ **Veritabanı** | SQL Server LocalDB |

---

## 🔐 Kimlik ve Hesap

- 📝 **Kayıt:** ad, soyad, kullanıcı adı, e-posta ve şifre. Aynı e-postayla ikinci hesap açılamaz.
- 🔢 **E-posta doğrulama:** kayıttan sonra e-postaya **6 haneli kod** gider (10 dakika geçerli). Doğrulanmayan hesap **giriş yapamaz**. Yeniden gönderme için 1 dakika bekleme süresi vardır.
- 🔒 **Giriş / çıkış:** 5 hatalı denemede hesap 5 dakika kilitlenir. Hata mesajları kullanıcı adı mı şifre mi yanlış belli etmez.
- 🔑 **Şifremi unuttum:** e-postaya **tek kullanımlık, 30 dakika geçerli** bağlantı gider. Süresi dolmuş veya kullanılmış bağlantı güvenli şekilde reddedilir. Hesabın var olup olmadığı belli edilmez.
- ⚙️ **Şifre değiştirme:** mevcut şifre doğrulanarak yapılır, oturum açık kalır.
- 🚫 **Hata ekranları:** özel **401 / 403 / 404** sayfaları.

---

## 📥 Posta Kutusu

- 📬 **Gelen Kutusu:** yalnızca oturum açan alıcının mesajları. Detay, okundu / okunmadı, yıldızlama, anlık arama, **kategori filtresi**, tarihe göre sıralama, okunmamış sayacı.
- ✍️ **Yeni Mesaj:** gönderen **Identity hesabından** alınır (formdan değil). Alıcı, konu, içerik ve kategori hem tarayıcıda hem sunucuda doğrulanır. Zengin metin editörü.
- 📤 **Gönderilenler:** gönderenin kendi mesajları.
- ⭐ **Yıldızlı:** kullanıcıya özel yıldızlı mesajlar.
- 📝 **Taslaklar:** kaydet, tekrar aç, düzenle ve gönder.
- 🗑️ **Çöp Kutusu:** geri al, kalıcı sil, çöpü boşalt. Her taraf kendi kutusundan siler, bir tarafın silmesi diğerini etkilemez.
- ↩️ **Yanıtla / İlet:** konu ön eki ve alıntı otomatik gelir, mesaj zinciri `ParentMessageId` ile tutulur.
- 🏷️ **Kategoriler:** veritabanından gelir, mesaj yazarken seçilir, listede filtrelenir.

---

## 📊 Dashboard ve Profil

- 📊 **Dashboard:** gelen, gönderilen, okunmamış, yıldızlı ve taslak sayıları, son mesajlar ve kategori dağılımı.
- 👤 **Profil:** ad, soyad, açıklama ve **fotoğraf yükleme**. Fotoğraf navbar'da ve kullanıcı menüsünde görünür.
- 🔔 **Bildirimler:** navbar'da okunmamış mesaj sayısı ve son 3 okunmamış mesaj.

---

## 🛡️ Öne Çıkan Teknik Detaylar

- 🧱 **Sahiplik denetimi:** tüm mesaj sorguları oturumdaki kullanıcının e-postasıyla sınırlanır. URL'deki mesaj numarası değiştirilerek başkasının mesajı **görülemez, düzenlenemez, silinemez**. Yetkisiz erişim `404` döner, mesajın var olduğu sızdırılmaz.
- 🧼 **XSS koruması:** zengin metin içeriği kaydedilmeden ve gösterilmeden önce **HtmlSanitizer** ile temizlenir.
- 🔏 **CSRF koruması:** tüm form ve AJAX isteklerinde antiforgery token doğrulanır.
- 🖼️ **Güvenli dosya yükleme:** uzantı (`jpg`, `jpeg`, `png`, `webp`), içerik türü ve en fazla **2 MB** kontrolü. Dosya adı `Guid` ile üretilir, eski fotoğraf diskten temizlenir.
- 🔗 **ViewComponent mimarisi:** sidebar ve navbar veritabanından beslenir (kategoriler, sayaçlar, kullanıcı bilgisi).
- 🔁 **PRG deseni:** form gönderimlerinden sonra yönlendirme ve `TempData` ile bildirim (toast).
- 🔑 **Gizli bilgi yönetimi:** SMTP şifresi kaynak kodda tutulmaz, **User Secrets** kullanılır.
- ✅ **Validasyon:** `[Required]`, `[StringLength]`, `[EmailAddress]`, `[Compare]`, `[MinLength]`, `[RegularExpression]`.
- 📨 **Hataya dayanıklı gönderim:** SMTP hata verse bile mesaj kaydedilir ve kullanıcıya bilgi verilir.

---

## 📁 Proje Yapısı

```
MYAcademy_IdentityEmail/
├── Context/           # EmailContext (Identity + EF Core)
├── Controllers/       # Register, Login, Password, Message, Profile, Dashboard, ErrorPages
├── Entities/          # AppUser, Message, Category
├── Migrations/        # Code First migration'lar
├── Models/            # ViewModel sınıfları
├── Services/          # IEmailService, EmailService, MailSettings
├── ViewComponents/    # Sidebar ve header bileşenleri
├── Views/             # Razor görünümleri ve Mailora teması
└── wwwroot/           # CSS, JS, uploads/profiles
```

---

## 🚀 Çalıştırma

**Gereksinimler:** .NET 10 SDK, SQL Server LocalDB, Gmail hesabı ve [Google Uygulama Şifresi](https://myaccount.google.com/apppasswords) (2 adımlı doğrulama açık olmalı)

**1) Veritabanını oluştur**

`Context/EmailContext.cs` içindeki bağlantı cümlesi varsayılan olarak `(localdb)\mssqllocaldb` üzerinde `IdentityEmailDb` veritabanını kullanır.

```bash
dotnet ef database update
```

Visual Studio'da Package Manager Console: `Update-Database`

**2) Kategorileri ekle**

Kategoriler koddan eklenmez, `Categories` tablosuna örnek veriyi ekle:

```sql
INSERT INTO Categories (CategoryName) VALUES
(N'İş ve Kariyer'), (N'Kişisel'), (N'Finans'), (N'Sosyal ve Etkinlik'), (N'Bildirimler'),
(N'Duyurular'), (N'Eğitim'), (N'Alışveriş'), (N'Seyahat'), (N'Teknoloji');
```

**3) Mail ayarlarını gir (User Secrets)**

```bash
dotnet user-secrets init
dotnet user-secrets set "MailSettings:SenderEmail" "gmail-adresin@gmail.com"
dotnet user-secrets set "MailSettings:Password" "google-uygulama-sifresi"
```

> Host (`smtp.gmail.com`) ve port (`587`) `appsettings.json` içindedir. User Secrets yalnızca **Development** ortamında okunur.

**4) Çalıştır**

```bash
dotnet run
```

| Adres | Açıklama |
| --- | --- |
| `https://localhost:{port}/Register/SignUp` | 📝 Kayıt |
| `https://localhost:{port}/Login/SignIn` | 🔐 Giriş |
| `https://localhost:{port}/Dashboard` | 📊 Dashboard |
| `https://localhost:{port}/Message/Inbox` | 📥 Gelen Kutusu |

---

## ⚠️ Bilinmesi Gerekenler

- 📌 **MailKit 4.17.0** sabittir, 5.x sürümü `SendAsync(MimeMessage)` çağrısını bozar.
- 📌 Gmail'de "Kimden" adresi uygulama şifresinin sahibi hesaptır. Mesajı yazan kullanıcının adresi **Reply-To** olarak eklenir.
- 📌 Doğrulama ve şifre sıfırlama bağlantıları geliştirme ortamında `localhost` adresi taşır, maili **bilgisayarda** açıp bağlantıya orada tıkla.
- 📌 Yeni hesaptan gelen mailler alıcıda **Spam / Gereksiz** klasörüne düşebilir.

---

## 🧭 Yol Haritası

- 📎 Ek dosya desteği
- 👥 CC / BCC alanları
- 🗃️ Arşiv klasörü
- 🔔 Anlık bildirimler (SignalR)

---

## 📚 Neler Öğrendim

ASP.NET Core Identity ile kimlik yönetimi, e-posta doğrulama ve şifre sıfırlama akışları, MailKit ile SMTP gönderimi, EF Core Code First ve Migration, kullanıcıya özel veri erişimi (yetkilendirme), XSS / CSRF korumaları, güvenli dosya yükleme ve ViewComponent tabanlı arayüz mimarisi.

---

<div align="center">

### 👨‍💻 Geliştirici

**Alperen Sazak**

.NET Identity E-Posta Case

⭐ Beğendiysen yıldızlamayı unutma!

</div>
