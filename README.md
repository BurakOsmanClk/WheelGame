# Zihin Çarkı – Unity (6000.6.0f1)

Tartışma ve zihin fırtınası için oyun tarzında bir çark. Play'e basınca bütün arayüz kod ile kurulur, sahneye hiçbir şey eklemek gerekmez.

## GitHub'dan Unity'ye çekme
1. Repoyu klonlayın: `git clone https://github.com/BurakOsmanClk/WheelGame.git` (veya GitHub Desktop > Clone).
2. Unity Hub > **Add** > **Add project from disk** > klonlanan klasörü seçin.
3. Proje açılınca herhangi bir sahnede **Play**'e basın. Game görünümünü **16:9** (1920x1080) yapın.

## Ekranlar
- **Başlangıç ekranı:** Çark kartları arasından seçim yapılır. Her kartta mini çark, kalan konu sayısı ve ilerleme çubuğu görünür.
  - **Tüm Konular** (53 konu) ve belgedeki 8 kategori için ayrı çarklar hazır gelir.
  - **Yeni Çark Oluştur** ile kendi çarkınızı açabilirsiniz (X ile silinir).
- **Oyun ekranı:** Işıklı altın çerçeveli çark, sağda seçenek listesi.
  - **ÇEVİR** butonu, çarkın ortası ya da **Boşluk** tuşu ile çevrilir.
  - Çark durunca seçilen dilim parlar, ardından konu konfetiyle büyük bir kartta gösterilir.
  - **Tartışıldı • Çarktan Çıkar:** konu çarktan kaldırılır. **Çarkta Kalsın:** kaldırılmaz.
  - Çarkta konu kalmayınca "Tebrikler" ekranı çıkar.
  - **Geri Getir**, **Konuları Yükle**, **Hepsini Sil** butonları; **Esc** ile menüye dönülür.
- Tüm çarklar ve ilerleme otomatik kaydedilir (PlayerPrefs).

## Android ve iOS
Oyun telefonda **dikey**, tablette ve PC'de **yatay** düzene kendiliğinden geçer, cihaz döndürülünce arayüz yeniden kurulur. Çentik ve alt çubuk alanları (safe area) boş bırakılır. Ekran oyun açıkken kararmaz, Android geri tuşu menüye döner veya çıkış sorar, konu çıkınca telefon titrer.

### Derleme
1. Unity Hub > Installs > 6000.6.0f1 > **Add modules**:
   - Android için **Android Build Support** (OpenJDK ve Android SDK & NDK Tools dahil)
   - iOS için **iOS Build Support** (iOS derlemesi için Mac ve Xcode gerekir)
2. Projeyi açın, üst menüden **Zihin Çarkı > Mobil Ayarlarını Uygula (Android + iOS)**'a tıklayın.
   Bu menü ana sahneyi (`Assets/Scenes/Main.unity`) oluşturur, uygulama adı, paket kimliği (`com.burakosmanclk.zihincarki`), ekran yönü, Android IL2CPP/ARM64 ve uygulama ikonunu ayarlar.
3. **File > Build Profiles** (veya Build Settings) > **Android** ya da **iOS** > **Switch Platform**.
4. Android: telefonu USB ile bağlayıp (Geliştirici seçenekleri > USB hata ayıklama açık) **Build And Run**, veya **Build** ile `.apk` alın.
   iOS: **Build** ile Xcode projesi oluşur. Mac'te Xcode'da açıp Signing & Capabilities'ten Apple hesabınızı seçerek iPhone'a yükleyin.

Unity Editor'da telefon görünümünü denemek için Game penceresinde çözünürlüğü **1080x1920** (dikey) seçin veya **Simulator** sekmesini kullanın.

## Dosyalar
| Dosya | İçerik |
|---|---|
| `WheelGame.cs` | Ana oyun: ekranlar, çevirme, sonuç kartı, diyaloglar |
| `WheelLibrary.cs` | Çarklar ve kaydet/yükle |
| `DefaultTopics.cs` | 53 tartışma konusu (buradan düzenlenebilir) |
| `WheelRenderer.cs` | Çark ve çerçeve çizimi |
| `UIKit.cs` | Arayüz yardımcıları ve prosedürel görseller |
| `UIEffects.cs` | Hover efekti, konfeti, arka plan parçacıkları, güvenli alan |
| `WheelItem.cs` | Seçenek veri sınıfı |
| `Editor/MobileSetup.cs` | "Zihin Çarkı" menüsü: mobil derleme ayarları, ikon, sahne |

Inspector ayarları için boş bir GameObject'e `WheelGame` ekleyebilirsiniz (dönüş süresi, tur sayısı, ses, çarkta metin/numara sınırı).
