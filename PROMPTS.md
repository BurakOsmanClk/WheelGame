# Zihin Çarkı – Geliştirme Promptları

Aşağıdaki promptlar Claude Code'a (ya da başka bir yapay zekâ asistanına) sırayla yapıştırılmak için hazırlandı. Her biri tek başına anlaşılacak şekilde yazıldı.

**Kullanım:** Önce **0. Bağlam** promptunu gönderin, ardından istediğiniz maddeyi. Promptları birer birer gönderin; her birinden sonra Unity'de deneyip çalıştığını görünce bir sonrakine geçin.

**İlk sürüm için önerilen sıra:** 1 → 2 → 16 → 9 → 10 → 12

> Mobil ayarlar için prompt gerekmez: Unity'de **Zihin Çarkı > Mobil Ayarlarını Uygula** menüsünü çalıştırıp oluşan dosyaları commit etmek yeterli.

---

## 0. Bağlam (önce bunu gönderin)

```text
Unity 6000.6.0f1 ile geliştirdiğim "Zihin Çarkı" adlı bir mobil tartışma çarkı oyunum var (GitHub: BurakOsmanClk/WheelGame). Tüm arayüz uGUI ile kod içinden kuruluyor, sahne/prefab yok. Dosyalar Assets/CarkOyunu/Scripts altında:
- WheelGame.cs: ana oyun (menü, oyun ekranı, çevirme, sonuç kartı, diyaloglar, dikey/yatay düzen)
- WheelLibrary.cs: WheelSet/WheelLibrary veri modeli, PlayerPrefs+JsonUtility kayıt
- WheelItem.cs: seçenek (category, title, text)
- DefaultTopics.cs: 53 varsayılan tartışma konusu
- WheelRenderer.cs: çark ve çerçeve dokusunu CPU'da piksel piksel çizer
- UIKit.cs: UI yardımcıları ve prosedürel sprite'lar
- UIEffects.cs: HoverScale, Confetti, FloatingParticles, SafeArea
- Editor/MobileSetup.cs: "Zihin Çarkı > Mobil Ayarlarını Uygula" menüsü
Kurallar: Türkçe arayüz metinleri kullan, mevcut kod stilini koru, hem dikey (telefon) hem yatay düzende çalışsın, eski Input Manager ve yeni Input System ile uyumlu kalsın. Değişiklikten sonra neyi değiştirdiğini kısaca özetle.
```

---

## Düzeltmeler

### 1. Çark yazılarının yönü

```text
WheelGame.cs içindeki RebuildLabels fonksiyonunda iki sorun var: (1) Metin modunda (seçenek sayısı showTextOnWheelUpTo veya altında) çarkın sol yarısındaki (açı 180–360°) yazılar baş aşağı duruyor; bu dilimlerde yazıyı 180° çevirip merkeze doğru okunur yap. (2) Numara modunda alt yarıdaki numaralar ters dönük ve 6 ile 9 karışıyor; numaraları her zaman ekrana göre dik tut ya da 6 ve 9'un altına nokta ekle. Çark dönerken de okunabilir kalmasını göz önünde bulundur.
```

### 2. Esc tuşu

```text
WheelGame.cs Update() içinde Esc/Android geri tuşu, yazı kutusu (input veya dialogInput) odaktayken de menüye dönüyor ya da diyaloğu kapatıyor. Yazı kutusu odaktayken Esc yalnızca yazmayı iptal etsin, menüye dönmesin.
```

### 3. Canvas performansı

```text
Zihin Çarkı'nda tüm arayüz tek bir Canvas'ta ve ampuller (UpdateBulbs), FloatingParticles, menüdeki dönen dekoratif çark, gösterge (pointerRt) ve konfeti her karede değiştiği için tüm Canvas her karede yeniden batch'leniyor. Bu hareketli öğeleri kendi alt Canvas'larına taşı (gerekirse GraphicRaycaster olmadan), statik arayüzün yeniden hesaplanmasını engelle. Görünüm ve çizim sırası değişmesin.
```

### 4. Çark çizim maliyeti

```text
WheelRenderer.Draw çark dokusunu her eklemede, silmede ve sonuçtaki yanıp sönmede (SpinRoutine içindeki 6 çizim) 512x512 piksel CPU'da yeniden çiziyor; düşük seviye telefonlarda takılma yapabilir. Çarkı yalnızca dilim sayısı değişince çiz. Seçilen dilimin parlaması ve diğerlerinin kararması için ayrı bir katman kullan (örneğin dilim şeklinde ayrı bir doku veya Image.fillAmount ile radyal dilim). Yanıp sönme yeniden çizim gerektirmesin.
```

### 5. Bellek sızıntısı

```text
WheelGame.RebuildForOrientation ekran dönünce Canvas'ı yok edip BuildUI'yi yeniden çağırıyor, ama BuildUI içinde oluşturulan dokular ve sprite'lar (MakeVerticalGradient, menü dekor çarkı dokusu, DrawFrame, MakePointer, MakeSunburst) yok edilmiyor; her dönüşte birkaç MB sızıyor. Bu dokuları bir kez oluşturup önbellekte tut ya da yeniden kurulumdan önce Destroy et.
```

### 6. Konu kimliği ve kayıt sürümü

```text
Zihin Çarkı'nda "Tüm Konular" çarkı ile kategori çarkları birbirinden habersiz: bir konu birinde tartışılınca diğerinde hâlâ duruyor. Ayrıca DefaultTopics.cs'ye yeni konu eklenince, oyunu daha önce açmış kullanıcıların kaydına gelmiyor. WheelItem'a kalıcı bir id ekle (varsayılan konular için sabit). Tartışılan konuları id ile ortak bir "tartışıldı" kümesinde tut, böylece tüm çarklarda geçerli olsun. WheelLibrary kaydına sürüm numarası ekle. Yüklerken eksik varsayılan konuları mevcut çarklara ekleyen, eski kayıtları kaybettirmeyen bir taşıma (migration) yaz.
```

### 7. Liste numaraları ve performans

```text
WheelGame.RebuildList her değişiklikte tüm satırları yok edip yeniden oluşturuyor ve numaralar her silmede kayıyor (dün 27 olan konu bugün 25 oluyor). Satırları yok etmek yerine yeniden kullan (pooling). Numaralandırmanın çark dilimleriyle eşleşmesi gerekiyor; bu eşleşmeyi koruyarak numaraların kullanıcıya daha az kafa karıştırıcı olması için bir çözüm öner ve uygula.
```

### 8. TextMeshPro'ya geçiş

```text
Zihin Çarkı tüm yazılarda eski UnityEngine.UI.Text kullanıyor. Unity 6'da UI paketiyle gelen TextMeshPro'ya (TMP_Text / TextMeshProUGUI, TMP_InputField) geç. UIKit.Txt, UIKit.MakeInput, BestFit karşılıkları (enableAutoSizing), Outline/Shadow efektlerinin TMP karşılıkları (outline, underlay) dahil. Türkçe karakterler (ğ, ş, ı, İ, ç, ö, ü) eksiksiz görünsün. TMP Essential Resources import edilmemişse ne yapılması gerektiğini README'ye ekle.
```

---

## Yeni özellikler

### 9. Tartışma süresi

```text
Zihin Çarkı'na tartışma süresi ekle. Sonuç kartında "Süreyi Başlat" butonu olsun. Varsayılan süre taraf başına 2 dakika, ayarlardan değiştirilebilsin. Büyük, okunaklı bir geri sayım göster. Son 10 saniyede renk değişsin ve tıklama sesi çıksın. Süre bitince ses ve titreşim ver. Duraklat/devam et ve "sıradaki taraf" butonları olsun. Dikey ve yatay düzende düzgün görünsün.
```

### 10. Taraf atama

```text
Zihin Çarkı'na taraf atama ekle. Çark bir konu seçince sonuç kartında oyuncular rastgele "Savunan" ve "Karşı Çıkan" olarak atansın (örn. "Burak savunuyor, Ayşe karşı çıkıyor"). Atama küçük bir animasyonla gösterilsin. "Tarafları Değiştir" butonu olsun. 2'den fazla oyuncu varsa iki kişi seçilsin, diğerleri "jüri" olsun. Tartışma süresi özelliği varsa onunla birlikte çalışsın.
```

### 11. Oyuncular ve sıra

```text
Zihin Çarkı'na oyuncu yönetimi ekle. Çark seçiminden önce ya da menüde oyuncu isimleri girilebilsin (2–8 kişi, ekle/sil). İsimler kaydedilsin. Oyun ekranının üstünde sıranın kimde olduğu görünsün ve her çevirişte sıra ilerlesin. İsteğe bağlı puanlama olsun: tartışma sonunda "kazananı seç" ile puan verilsin, menüde skor tablosu görünsün.
```

### 12. Ayarlar ekranı

```text
Zihin Çarkı'na menüden açılan bir Ayarlar ekranı ekle. Şu an sadece Unity Inspector'da olan ayarlar burada değiştirilebilsin: ses açık/kapalı, titreşim açık/kapalı, dönüş süresi (kısa/normal/uzun), çarkta metin yerine numara gösterme sınırı, tartışma süresi. Ayarlar PlayerPrefs'e kaydedilsin. "Tüm verileri sıfırla" seçeneği onay diyaloğuyla birlikte olsun.
```

### 13. Seçenek düzenleme

```text
Zihin Çarkı'nın oyun ekranındaki seçenek listesinde bir satıra dokununca seçeneği düzenleme diyaloğu açılsın: metni değiştir, kaydet, sil. Mevcut ShowDialog altyapısını genişlet. Varsayılan konularda da düzenleme yapılabilsin, değişiklik kaydedilsin.
```

### 14. Toplu ekleme ve paylaşma

```text
Zihin Çarkı'na iki özellik ekle. (1) Toplu ekleme: "Toplu Ekle" butonu, çok satırlı bir yazı kutusu açsın; her satır ayrı bir seçenek olarak eklensin, boş ve tekrar eden satırlar atlansın. (2) Paylaşma: bir çarkı metin olarak (ad + seçenekler) panoya kopyala (GUIUtility.systemCopyBuffer) ve panodaki metinden yeni çark oluştur. Böylece WhatsApp ile çark gönderilip alınabilsin.
```

### 15. Geçmiş

```text
Zihin Çarkı'na tartışma geçmişi ekle. Her çarkta tartışılan konular tarih ve saatleriyle saklansın. Oyun ekranında "Geçmiş" butonu tartışılan konuların listesini açsın. Her konunun yanında "Geri Getir" butonu olsun, konu tek tek çarka geri dönebilsin. Mevcut "Geri Getir (n)" butonu hepsini geri getirmeye devam etsin.
```

### 16. Çiftler ve arkadaş içeriği

```text
Zihin Çarkı için DefaultTopics.cs'ye iki yeni kategori ekle; her biri ayrı bir çark olarak menüde görünsün. (1) "Çiftler İçin": 40 soru. Birbirini tanımaya, anılara, geleceğe, değerlere ve eğlenceli ikilemlere yönelik olsun. Samimi ama rahatsız edici olmayan bir ton kullan. (2) "Arkadaş Grubu": 40 soru. Eğlenceli tartışmalar, "hangisini seçerdin" soruları, hafif felsefi sorular. Sorular Türkçe ve doğal olsun, birbirini tekrar etmesin. Mevcut kayıtlı kullanıcılara da gelsinler (konu kimliği/taşıma yapısı varsa onu kullan).
```

### 17. İlk açılış rehberi

```text
Zihin Çarkı'na ilk açılışta bir kez gösterilen kısa bir rehber ekle: 3–4 kaydırılabilir kart ("Bir çark seç", "Çevir", "Konuyu tartışın", "Tartışıldı'ya bas, konu çarktan çıksın"). Atla butonu ve sayfa noktaları olsun, dikey ve yatay düzende düzgün görünsün. Ayarlar ekranından tekrar açılabilsin.
```

### 18. İngilizce dil desteği

```text
Zihin Çarkı'na İngilizce dil desteği ekle. Arayüzdeki tüm Türkçe metinleri bir dil tablosuna taşı (basit bir Dictionary veya Unity Localization paketi). Cihaz dili İngilizceyse İngilizce başlasın, ayarlardan değiştirilebilsin. Varsayılan konuların İngilizce çevirilerini de ekle. Kullanıcının kendi eklediği seçenekler çevrilmesin.
```

---

## Son kontrol

### 19. Cihaz testi kontrol listesi

```text
Zihin Çarkı'nı gerçek bir Android telefonda test edeceğim. Bana adım adım bir test kontrol listesi hazırla: kurulum, menü, çark seçimi, çevirme, sonuç kartı, ekleme/silme, ekran döndürme, geri tuşu, uygulamayı arka plana alıp dönme, kapatıp açınca verilerin durması, düşük pil ve küçük ekran. Her madde için "beklenen sonuç"u yaz. Ayrıca Android'de hata loglarını (adb logcat veya Unity Android Logcat paketi) nasıl toplayacağımı anlat.
```
