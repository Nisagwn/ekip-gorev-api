# Kararlar

## 1. İş kuralları `TaskItem` sınıfının içinde

**Karar:** Beş kuralın hepsi [TaskItem.cs](src/EkipGorevApi/Domain/TaskItem.cs) içinde. Özelliklerin `set`'i kapalı; durum yalnızca `ChangeStatus`, atanan kişi yalnızca `AssignTo` ile değişir. `TaskService` gereken veriyi yükler, kararı `TaskItem` verir.

**Neden:** 3 aktif görev sınırı iki yoldan delinebiliyor: görevi başlatarak ve atanan kişiyi değiştirerek. İki yol da aynı `EnsureActiveTaskLimit` metodundan geçiyor. Ayrıca kurallar veritabanı olmadan test edilebiliyor.

**Alternatif:** Kuralları serviste `if` bloklarıyla yazmak veya her kural için ayrı bir sınıf açmak.

**Bedeli:** `TaskItem` kişinin diğer görevlerini bilmediği için aktif görev sayısını parametre olarak alıyor. Servis yanlış sayı verirse kural da yanlış çalışır. Bunu HTTP üzerinden çalışan testlerle kontrol ediyorum.

## 2. SQLite ve EF Core

**Karar:** Veritabanı SQLite, erişim EF Core. Tablolar ve dört kullanıcı migration ile ilk açılışta oluşuyor.

**Neden:** Projenin temiz bir bilgisayarda birkaç komutla açılması isteniyor; SQLite sunucu veya Docker gerektirmiyor. Dört kişilik bir ekibin yazma yükü de SQLite'ın sınırlarının çok altında.

**Alternatif:** PostgreSQL. Birden fazla API sunucusu çalışacak olsaydı onu seçerdim.

**Bedeli:** Aynı anda tek yazma işlemi yapılabiliyor. Rapor sorgusundaki `julianday` SQLite'a özel; veritabanı değişirse o sorgu yeniden yazılır.

## 3. Kullanıcı `X-User-Id` başlığıyla geliyor

**Karar:** Her `/api` isteğinde kullanıcının Id'si başlıkta gönderiliyor. [CurrentUserMiddleware](src/EkipGorevApi/Infrastructure/CurrentUserMiddleware.cs) kullanıcıyı veritabanında buluyor, bulamazsa `401` dönüyor.

**Neden:** Giriş ekranı ve JWT istenmiyor. Başlık bütün metotlarda aynı şekilde çalışıyor, istek gövdesine karışmıyor ve Swagger'da bir kez girmek yetiyor. İleride gerçek kimlik doğrulama gelirse yalnızca bu middleware değişir.

**Alternatif:** Id'yi sorgu parametresi veya gövdede almak. `GET` ve `DELETE` isteklerinde gövde kullanışlı değil, sorgu parametresi de filtrelerle karışırdı.

**Bedeli:** Güvenli değil; isteyen başkasının Id'sini yazabilir. Bu haliyle internete açılmamalı.

## 4. Başlama ve bitiş zamanı hem geçmişte hem görevde

**Karar:** Her durum değişikliği `StatusChanges` tablosuna yazılıyor. Ayrıca `Tasks` tablosunda `StartedAt` ve `CompletedAt` sütunları var. Alt görevler ayrı `SubTasks` tablosunda.

**Neden:** Ortalama tamamlama süresi yalnızca geçmişten hesaplansaydı, geçmiş tablosunu her görev için iki kez birleştirmek gerekirdi. Görevler geri taşınamadığı için bu iki tarih bir kez yazılıyor ve sonradan değişmiyor. Alt görevin atanan kişisi, son tarihi ve durum akışı olmadığı için onu ayrı ve küçük bir tablo yaptım.

**Alternatif:** Yalnızca geçmiş tablosunu tutmak; alt görevi de `ParentId` ile bir görev saymak.

**Bedeli:** Aynı bilgi iki yerde. İkisi de `ChangeStatus` içinde yazılıp aynı transaction'da kaydediliyor. İleride görevi geri taşımak istenirse bu sütunların anlamı yeniden düşünülmeli.

## 5. Tek proje, repository katmanı yok

**Karar:** API tek proje ve klasörlere ayrılmış. `TaskService`, `DbContext`'i doğrudan kullanıyor. Repository, MediatR, AutoMapper gibi katman veya kütüphaneler eklemedim.

**Neden:** Dört tablo ve iki servis var. Repository burada EF Core metotlarını yeniden adlandırmaktan öteye geçmezdi. Testler de sahte repository yerine gerçek SQLite dosyasıyla çalışıyor.

**Alternatif:** Domain, Application, Infrastructure ve API olarak ayrılmış dört proje.

**Bedeli:** Katman sınırlarını derleyici korumuyor; `Domain` klasörünün EF Core'a bağlanmaması dikkat istiyor.

---

## İş yükü raporu

Sorgu [WorkloadReportService.cs](src/EkipGorevApi/Services/WorkloadReportService.cs) içinde ve tek seferde çalışıyor. `Users` tablosundan başladığı için görevi olmayan kullanıcılar da geliyor. Her kullanıcı için üç küçük alt sorgu var: açık, geciken ve son 30 günün ortalaması. Tarih farkının ortalamasını EF Core'un SQLite sağlayıcısında LINQ ile yazamadığım için ham SQL kullandım; değerler parametre olarak gidiyor.

| İndeks | Kullanıldığı yer |
|---|---|
| `(AssigneeId, Status, DueDate)` | Açık ve geciken sayıları, 3 aktif görev kontrolü |
| `(AssigneeId, CompletedAt, StartedAt)` | Son 30 günün ortalaması |

Sorgu planında üç alt sorgu da `SEARCH ... USING COVERING INDEX` görünüyor; yani tablonun kendisi okunmuyor.

**Ölçüm** (10.000 görev, kendi bilgisayarım, Debug derlemesi, 100 tekrarın medyanı):

| | Süre |
|---|---|
| Yalnızca SQL, indekslerle | 0,27 ms |
| Yalnızca SQL, indeksler silinince | 6,0 ms |
| HTTP isteğinin tamamı | 2,6 ms |

Uygulama açıldıktan sonraki ilk rapor isteği yaklaşık 230 ms sürüyor.

İlk denemem `GROUP BY` kullanan iki alt sorgu ve `Status` ile `CompletedAt`'le başlayan indekslerdi. Süresi 3 ms'ydi. Plana bakınca `CompletedAt` indeksinin hiç kullanılmadığını, bütün görevlerin tarandığını gördüm. Kullanıcı sayısı az, görev sayısı çok olduğu için kullanıcı başına indeksten arama yapan bu hale geçtim. Bedeli: kullanıcı sayısı binlere çıkarsa kullanıcı başına üç arama pahalılaşır.

## Düşünme sorusu: aynı anda başlatılan iki görev

**1. Benim kodumda ne olur?** Biri başarılı olur, diğeri `409 active_task_limit_reached` alır. `ChangeStatusAsync` aktif görevleri saymadan önce transaction açıyor. SQLite sağlayıcısı bunu `BEGIN IMMEDIATE` ile başlatıyor, yani yazma kilidi okumadan önce alınıyor. İkinci istek ilki kaydedilene kadar bekliyor, sonra sayıyı 3 olarak okuyor ve reddediliyor. Transaction olmasaydı ikisi de 2 okur ve Mehmet'in 4 aktif görevi olurdu.

**2. Sınırın aşılmasını nasıl önlerim?** Sayma ve kaydetmeyi bölünemez tek bir işlem yaparak. SQLite'ta yukarıdaki yeterli. PostgreSQL'de varsayılan transaction bunu engellemez; orada saymadan önce atanan kullanıcının satırını `SELECT ... FOR UPDATE` ile kilitlerdim. Böylece yalnızca aynı kişinin istekleri birbirini beklerdi. Atanan kişiyi değiştirme de aynı korumayı kullanıyor.

---

## Ek özellikler

**Eşzamanlılık koruması ve testi.** Yukarıdaki çözüm kodda var. [ConcurrencyTests.cs](tests/EkipGorevApi.Tests/ConcurrencyTests.cs) iki isteği gerçekten çakıştırıyor. Yazdığım ilk test transaction'ı kaldırınca da geçiyordu, çünkü istekler çakışacak kadar uzun sürmüyordu. Bu yüzden testte sayma ile kaydetme arasına gecikme koydum. Şimdi transaction kaldırılınca test başarısız oluyor. Kazancı: kuralın en kolay gözden kaçacak açığı kapalı ve kapalı kaldığı test ediliyor.

**GitHub Actions.** Her push'ta proje temiz bir Linux makinede derlenip test ediliyor. Projeyi Windows'ta geliştirdim; bu adım kendi bilgisayarıma bağlı kalmadığını gösteriyor.

---

## Belgede belirtilmeyen durumlar

- **Tamamlanmış göreve alt görev eklenemez.** Yoksa Done durumunda ama açık alt görevi olan bir görev oluşur ve 2. kural dolaylı olarak bozulurdu.
- **Durum `PUT /api/tasks/{id}` ile değişmez.** İstekte `status` varsa sessizce yok saymak yerine `400` dönüyor.
- **Alt görevi herkes tamamlayabilir.** Belge yalnızca görevin durumunu kısıtlıyor.
- **Atanan kişiyi herkes değiştirebilir.** Belge güncellemeyi herkese açıyor. Sonucu şu: Zeynep, Mehmet'in görevini önce kendine atarsa ilerletebilir. Kuralı kendim daraltmak istemedim; gerçek bir projede ekibe sorardım.
- **Son gün gecikme sayılmaz.** Son tarih saat içermiyor; görev ertesi gün gecikmiş olur. Gün UTC'ye göre değişiyor, yani Türkiye'de gece 03.00'te.
- **Geçmiş bir son tarihle görev açılabilir.** Gecikmiş bir iş sonradan kaydedilebilmeli.
- **Raporda görev, şu anda atanan kişiye yazılır.** Atanan kişi değişince eski sahibinin sayıları da değişir.
- **Görev silinince alt görevleri ve durum geçmişi de silinir.** Silinen görev rapordan da çıkar.

## Bilerek yapmadıklarım

- Alt görevi silme, yeniden adlandırma veya tekrar açma: istenmiyor.
- Atama ve başlık gibi değişikliklerin geçmişi: yalnızca durum geçmişi isteniyor.
- Görev düzenlemede çakışma uyarısı: iki kişi aynı anda başlığı değiştirirse son kaydeden kazanır.
