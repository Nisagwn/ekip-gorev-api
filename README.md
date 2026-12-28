# Ekip Görev API'si

Küçük bir yazılım ekibinin görevlerini, alt görevlerini ve iş yükünü takip ettiği REST API.
C# / .NET 9 Web API, EF Core ve SQLite ile yazıldı. Tasarım kararları [KARARLAR.md](KARARLAR.md) dosyasında.

## Kurulum ve çalıştırma

Gerekenler: Git ve [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0). Ayrı bir veritabanı kurulumu gerekmez.

```
git clone https://github.com/Nisagwn/ekip-gorev-api.git
cd ekip-gorev-api
dotnet run --project src/EkipGorevApi
```

Swagger sayfası: <http://localhost:5284/swagger>

Veritabanı (`src/EkipGorevApi/ekipgorev.db`) ve dört kullanıcı ilk açılışta oluşur. Sıfırdan başlamak için uygulamayı
durdurup `ekipgorev.db*` dosyalarını sil.

## Farklı kullanıcılarla istek atma

Her istekte kullanıcının Id'si `X-User-Id` başlığıyla gönderilir. Başlık yoksa veya kullanıcı bulunamazsa cevap `401` olur.

| Id | Kullanıcı | Rol |
|---|---|---|
| 1 | Ayşe | Yönetici (`Manager`) |
| 2 | Mehmet | Üye (`Member`) |
| 3 | Zeynep | Üye (`Member`) |
| 4 | Can | Üye (`Member`) |

- **Swagger:** sağ üstteki **Authorize** düğmesine Id'yi yaz. Kullanıcı değiştirmek için önce **Logout**.
- **Hazır istekler:** [EkipGorevApi.http](EkipGorevApi.http) iş kurallarını sırayla dener (Visual Studio, Rider veya VS Code REST Client).
- **curl:** `curl -H "X-User-Id: 2" http://localhost:5284/api/tasks`

## Adresler

| Metot | Adres | Açıklama |
|---|---|---|
| GET | `/api/users` | Kullanıcılar |
| GET | `/api/tasks?status=&assigneeId=&page=1&pageSize=20` | Görev listesi (`pageSize` en fazla 100) |
| POST | `/api/tasks` | Görev oluşturma |
| GET / PUT / DELETE | `/api/tasks/{id}` | Görüntüleme, güncelleme, silme |
| PUT | `/api/tasks/{id}/status` | Durum değiştirme |
| GET | `/api/tasks/{id}/history` | Durum geçmişi |
| POST | `/api/tasks/{id}/subtasks` | Alt görev ekleme |
| POST | `/api/tasks/{id}/subtasks/{subTaskId}/complete` | Alt görevi tamamlama |
| GET | `/api/reports/workload` | İş yükü raporu |

Durumlar: `ToDo`, `InProgress`, `Done`. Öncelikler: `Low`, `Medium`, `High`. Zamanlar UTC'dir.

### Hata cevapları

Hatalar `application/problem+json` biçimindedir. İş kuralı ve doğrulama hatalarında, istemcinin metne bağlı kalmaması için sabit bir `code` alanı bulunur:

```json
{
  "title": "İş kuralı ihlali",
  "status": 409,
  "detail": "Görevin tamamlanmamış 1 alt görevi var.",
  "code": "open_subtasks"
}
```

| Kod | Ne zaman |
|---|---|
| 400 | Eksik veya geçersiz alan, var olmayan atanan kişi |
| 401 | Kullanıcı belirtilmemiş veya bulunamadı |
| 403 | Durumu değiştirme yetkisi yok |
| 404 | Görev veya alt görev yok |
| 409 | İş kuralı ihlali: durum sırası, açık alt görev, 3 aktif görev sınırı |

## Testler

```
dotnet test
```

## 10.000 görevlik örnek veri

Örnek veri ayrı bir veritabanına (`ekipgorev-sample.db`) yazılır. Aktif görev sınırına uymadığı için ana veritabanına
karışırsa yeni görev başlatmak mümkün olmaz.

```
dotnet run --project src/EkipGorevApi -- seed --environment Sample
dotnet run --project src/EkipGorevApi -- --environment Sample
```

İlk komut veriyi ekleyip çıkar, ikincisi API'yi bu veriyle açar. İlk komut her çalıştırıldığında 10.000 görev daha ekler.

## Proje yapısı

```
src/EkipGorevApi
  Domain          Görev modeli ve iş kuralları (TaskItem.cs)
  Services        Veriyi yükleyen, kuralları çağıran ve kaydeden katman; rapor sorgusu
  Controllers     HTTP adresleri
  Contracts       İstek ve cevap modelleri
  Data            DbContext, migration'lar, örnek veri
  Infrastructure  Kullanıcı tanıma, hata cevapları, Swagger ayarı
tests/EkipGorevApi.Tests
```
