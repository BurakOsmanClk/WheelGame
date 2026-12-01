# Şans Çarkı – Unity

Kurulum gerektirmeyen tek scriptlik çark projesi. Play'e basınca çark, liste, butonlar ve sonuç ekranının hepsi kod tarafından oluşturulur.

## GitHub'dan Unity'ye çekme
1. Repoyu klonlayın: `git clone <repo-adresi>` (veya GitHub Desktop > Clone).
2. Unity Hub > **Add** > **Add project from disk** > klonlanan klasörü seçin.
3. Hub sürüm sorarsa yüklü Unity sürümünüzü seçin (2021.3+ / Unity 6, sürüm yükseltmesini onaylayın).
4. Proje açılınca herhangi bir sahnede **Play**'e basın. Game görünümünü **16:9** yapın.

### Alternatif: Var olan bir projeye ekleme
`Assets/CarkOyunu` klasörünü kendi projenizin `Assets` klasörüne kopyalayıp Play'e basın.

> Sahneye bir şey eklemeniz gerekmez. İsterseniz boş bir GameObject'e `WheelGame` bileşenini ekleyip varsayılan seçenekleri ve dönüş süresini Inspector'dan değiştirebilirsiniz.

## Kullanım
- **Ekleme:** Sağdaki kutuya soruyu ya da seçeneği yazıp **+ Ekle**'ye basın veya Enter'a basın.
- **Silme:** Listedeki satırın yanındaki **X** butonu.
- **Çevirme:** **ÇEVİR** butonu, çarkın ortasına tıklamak ya da **Boşluk** tuşu.
- Çark durunca seçilen dilim yanıp söner ve parlar, diğer dilimler kararır. Ardından sonuç büyük bir kartta gösterilir.
- **Devam (çarktan kaldır):** Seçenek çarktan çıkar ve kalanlarla devam edersiniz.
- **Çarkta Kalsın:** Seçenek çıkarılmadan devam edilir.
- **Çıkanları Geri Getir:** Çarktan çıkmış seçenekleri geri ekler.
- **Hepsini Sil:** Tüm seçenekleri temizler.
- Seçenekler otomatik kaydedilir (PlayerPrefs), oyunu kapatıp açınca da durur.

## Build
File > Build Settings > sahneyi ekleyin > Build. Windows, Mac ve WebGL'de çalışır.
