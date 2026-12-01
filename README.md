# Şans Çarkı – Unity

Kurulum gerektirmeyen tek scriptlik çark projesi. Play'e basınca çark, liste, butonlar ve sonuç ekranının hepsi kod tarafından oluşturulur.

## GitHub'dan Unity'ye çekme
1. Repoyu klonlayın: `git clone <repo-adresi>` (veya GitHub Desktop > Clone).
2. Unity Hub > **Add** > **Add project from disk** > klonlanan klasörü seçin.
3. Proje Unity **6000.6.0f1** içindir; Hub bu sürümle açar.
4. Proje açılınca herhangi bir sahnede **Play**'e basın. Game görünümünü **16:9** yapın.

### Alternatif: Var olan bir projeye ekleme
`Assets/CarkOyunu` klasörünü kendi projenizin `Assets` klasörüne kopyalayıp Play'e basın.

> Sahneye bir şey eklemeniz gerekmez. İsterseniz boş bir GameObject'e `WheelGame` bileşenini ekleyip varsayılan seçenekleri ve dönüş süresini Inspector'dan değiştirebilirsiniz.

## İçerik
Çark, *Tartışma ve Zihin Fırtınası* belgesindeki **53 tartışma konusuyla** (8 kategori) açılır. Konular `Assets/CarkOyunu/Scripts/DefaultTopics.cs` dosyasındadır, buradan düzenlenebilir.
- Çarkta 12'den fazla seçenek varsa dilimlerde **numara** gösterilir, numaralar sağdaki listeyle eşleşir (Inspector'da `showTextOnWheelUpTo` ile değiştirilebilir).
- Sonuç kartında kategori, başlık (tarihsel olaylarda) ve sorunun tamamı yazar.

## Kullanım
- **Ekleme:** Sağdaki kutuya soruyu ya da seçeneği yazıp **+ Ekle**'ye basın veya Enter'a basın.
- **Silme:** Listedeki satırın yanındaki **X** butonu.
- **Çevirme:** **ÇEVİR** butonu, çarkın ortasına tıklamak ya da **Boşluk** tuşu.
- Çark durunca seçilen dilim yanıp söner ve parlar, diğer dilimler kararır. Ardından sonuç büyük bir kartta gösterilir.
- **Devam (çarktan kaldır):** Seçenek çarktan çıkar ve kalanlarla devam edersiniz.
- **Çarkta Kalsın:** Seçenek çıkarılmadan devam edilir.
- **Çıkanları Geri Getir:** Çarktan çıkmış seçenekleri geri ekler.
- **Konuları Yükle:** Çarkı 53 tartışma konusuyla baştan doldurur.
- **Hepsini Sil:** Tüm seçenekleri temizler.
- Seçenekler otomatik kaydedilir (PlayerPrefs), oyunu kapatıp açınca da durur.

## Build
File > Build Settings > sahneyi ekleyin > Build. Windows, Mac ve WebGL'de çalışır.
