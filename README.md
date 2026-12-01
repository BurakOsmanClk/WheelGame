# Şans Çarkı – Unity (6000.6.0f1)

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

## Dosyalar
| Dosya | İçerik |
|---|---|
| `WheelGame.cs` | Ana oyun: ekranlar, çevirme, sonuç kartı, diyaloglar |
| `WheelLibrary.cs` | Çarklar ve kaydet/yükle |
| `DefaultTopics.cs` | 53 tartışma konusu (buradan düzenlenebilir) |
| `WheelRenderer.cs` | Çark ve çerçeve çizimi |
| `UIKit.cs` | Arayüz yardımcıları ve prosedürel görseller |
| `UIEffects.cs` | Hover efekti, konfeti, arka plan parçacıkları |
| `WheelItem.cs` | Seçenek veri sınıfı |

Inspector ayarları için boş bir GameObject'e `WheelGame` ekleyebilirsiniz (dönüş süresi, tur sayısı, ses, çarkta metin/numara sınırı).
