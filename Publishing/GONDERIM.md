# Tidebound: CrazyGames gönderim dosyası

## Senin yapman gerekenler

Bunlar kimlik, ödeme ve onay içerdiği için senin elinle yapılmalı.

1. https://developer.crazygames.com adresinde geliştirici hesabı aç. Sorduğu stüdyo / geliştirici adını sen seçiyorsun.
2. Hesabın Billing bölümünde ödeme ve vergi bilgilerini gir (Tipalti). Ödemeyi şimdilik bekletmek istersen "Hold payments" seçeneği var. En düşük ödeme 100 €.
3. "Submit a game" ile yeni oyun aç, aşağıdaki dosyaları ve metinleri yükle.
4. Göndermeden önce portalın önizleme aracında oyunu aç: yükleniyor mu, ses var mı, kayıt kalıyor mu bak.

## Yüklenecek dosyalar

| Alan | Dosya |
|---|---|
| Oyun paketi (WebGL) | yalnızca `Builds/WebGL/Build` klasörü (portal `index.html` istemiyor) |
| Kapak yatay 1920x1080 | `Publishing/kapak_yatay_1920x1080.png` |
| Kapak dikey 800x1200 | `Publishing/kapak_dikey_800x1200.png` |
| Kapak kare 800x800 | `Publishing/kapak_kare_800x800.png` |
| Video yatay | `Publishing/video_yatay.mp4` |
| Video dikey | `Publishing/video_dikey.mp4` |

Kapaklar ve videolar oyunun kendi modellerinden üretildi; kapaktaki yazı elle çizildi (yazı tipi kullanılmadı). Videolar sessiz, 18 saniye, kapak karesiyle başlıyor; sınır 20 saniye ve 50 MB. Başlık, sitenin "New" gibi etiketler koyduğu sol üst köşenin dışında tutuldu.

İlk sürüm 2026-12-19'da gönderildi.

**Stüdyo adı:** hesap açarken sorulur, sen seçersin. Aklında yoksa birkaç öneri: Tidewright Games, Little Harbor Studio, Lantern Pier Games. Kullanmadan önce CrazyGames'te ve aramada aynı adı kullanan var mı bak.

## Formdaki metinler (İngilizce)

Formun alan adları belgelerde yazmıyor; aşağıdakileri uyan alanlara yapıştır.

**Title**

```
Tidebound
```

**Short description**

```
Catch fish, sell them and turn a tiny dock into a busy harbor. Sail to the island, open an aquarium and dive for rare fish.
```

**Description**

```
Tidebound is a relaxing fishing and harbor building game.

You start with a rod, a basket and a small wooden dock. Stand in a fishing ring to catch fish, sell them at the market and spend the gold on upgrades that make your harbor grow: bigger baskets, a helper, crab and squid waters, a restaurant and a shipyard.

When your ship is ready, sail to the island on the horizon. Build an aquarium there, hunt the fish for each tank with your harpoon and fill your fish journal with 46 species.
```

**Controls**

```
WASD / Arrow keys - move and swim
E - use and buy (hold E to come up from a dive)
J - fish journal
P - settings and pause
Mouse - look around under water
Left click - fire the harpoon
Space / Shift - swim up and down
F - headlight
```

## Formdaki seçimler

- **Kategori / etiket:** Casual veya Simulation; etiketlerde fishing, idle, management, 3D, relaxing benzeri olanlar.
- **Yön:** yatay (landscape).
- **Mobil destek:** yok. Oyun klavye ve fare ile oynanıyor, dokunmatik kontrol yapılmadı.
- **İlerleme kaydı (Progress Save):** açık. Oyun CrazyGames SDK'nın kayıt modülünü kullanıyor.
- **Reklam:** ilk aşama (Basic Launch) reklamsız; oyunda reklam kapalı.

## Onaylanıp Full Launch'a geçince

`Assets/_Tidebound/Data/HarborConfig.asset` içinde `adsEnabled` 1 yapılır, sahne yeniden kurulur, yeni paket yüklenir.

## Güncelleme yaparken

Kayıt, listelerdeki sıraya bağlı. Yeni içerik listelerin sonuna eklenir, var olanların sırası değiştirilmez; yoksa oyuncuların kaydı bozulur.
