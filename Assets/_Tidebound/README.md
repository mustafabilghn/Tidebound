# Tidebound

Balıkçılık, liman işletmesi, otomatik balıkçı tekneleri ve ticaret üzerine kurulu işletme büyütme oyunu.
Oyunun kodu, sahnesi ve kendi assetleri bu klasördedir.

## Oynama

1. `Assets/_Tidebound/Scenes/Tidebound_Prototype.unity` sahnesini aç
   (veya menü: **Tidebound > Prototip Sahnesini Aç**).
2. Play'e bas. Yürüme: WASD veya yön tuşları.
   Balık günlüğü: **J** (veya sol üstteki kitap düğmesi) açar, **Esc** kapatır; **A/D** ya da yön tuşları ve sekmeler sayfa çevirir. Sayfa çevirme sesi `Pixabay/turnpage-99756.mp3` (`SoundMix.Page`).

Sahne, Build Settings'te ilk (başlangıç) sahnedir.

## Klasörler

| Klasör | İçerik |
| --- | --- |
| `Scripts/` | Oyun kodu (`Tidebound.Runtime`) |
| `Editor/` | Sahne kurucu, menüler ve referans kontrolü (`Tidebound.Editor`) |
| `Scenes/` | `Tidebound_Prototype` |
| `Data/` | Oyun ayarları |
| `Materials/`, `Meshes/`, `Textures/`, `Fonts/`, `Shaders/`, `Animations/` | Görsel assetler |

## Oyun döngüsü

Balık tut (sepete dolar) → satış tezgâhına taşı → alıcı tekne satın alır → parayı topla → geliştirme al.
Hepsi yürüyerek yapılır; tuş veya menü yoktur.

Geliştirmeler sırayla açılır ve her biri bir işi kolaylaştırır veya devralır:

| Sıra | Geliştirme | Etkisi | Fiyat |
| --- | --- | --- | --- |
| 1 | Big Basket (Büyük Sepet) | 5 yerine 8 balık | 8 |
| 2 | Advanced Fishing Net (Gelişmiş Balıkçılık Ağı) | Balık 1,5 yerine 1 sn | 14 |
| 3 | Speed Boots (Hızlı Çizmeler) | Yürüme hızı 3,5 yerine 4,8; çizmeler kırmızı olur | 18 |
| 4 | Cashier (Kasiyer) | Parayı toplar | 22 |
| 5 | Auto Fishing Boat (Otomatik Tekne) | Avlanır, balığı doğrudan tezgâha boşaltır (seferde 6) | 35 |
| 6 | Bigger Boat Net (Büyük Tekne Ağı) | Teknede seferde 12 balık | 45 |
| 7 | Powerful Engine (Güçlü Motor) | Tekne seferi kısalır | 60 |
| 8 | Sea Bass Cove (Levrek Koyu) | Yeni iskele, levrek avı, levrek tezgâhı ve alıcıları açılır | 90 |
| 9 | Double Rod (Çift Olta) | Levrek 2 yerine 1,4 sn'de çıkar | 60 |
| 10 | Bait Bucket (Yem Kovası) | Sürü 4 yerine 8 balıkta bir yer değiştirir; sürü büyür | 110 |
| 11 | Sea Bass Cashier (Levrek Kasiyeri) | Levrek parasını o toplar | 170 |
| 12 | Golden Bass (Altın Levrek) | Sürüde ara sıra altın levrek belirir; o sırada tutulan balık +30 altın | 200 |
| 13 | Sea Bass Boat (Levrek Teknesi) | Seferde 3 levrek getirir, doğrudan levrek tezgâhına boşaltır | 250 |
| 14 | Bigger Bass Net (Büyük Levrek Ağı) | Levrek teknesi seferde 6 levrek getirir; teknede sarı mantarlar belirir | 320 |
| 15 | Powerful Bass Engine (Güçlü Levrek Motoru) | Yolculuk ve avlanma 5,5 yerine 3,5 sn; kıçta iki motor belirir | 400 |
| 16 | Crab Cove (Yengeç Koyu) | Adanın batısında yeni güverte, 2 tuzak, yengeç tezgâhı ve alıcıları | 650 |
| 17 | More Traps (Daha Çok Tuzak) | 2 yerine 4 tuzak | 300 |
| 18 | Tasty Bait (Lezzetli Yem) | Tuzak 12 yerine 7 sn'de dolar | 380 |
| 19 | Pack Basket (Sırt Küfesi) | Sepet 8 yerine 16 alır; direkli, rulo örtülü küfeye dönüşür | 450 |
| 20 | Bigger Traps (Büyük Tuzaklar) | Dolu tuzakta 2 yerine 4 yengeç; kafesler büyür | 500 |
| 21 | Crab Cashier (Yengeç Kasiyeri) | Yengeç parasını toplar | 600 |
| 22 | Crab Helper (Yengeç Yardımcısı) | Tuzakları çekip yeniden bırakır, yengeçleri tezgâha taşır | 750 |
| 23 | Bigger Crate (Büyük Kasa) | Yardımcı her tuzaktan çeyrek kat fazla yengeç getirir (4 yerine 5) ve iki tuzak taşır | 850 |
| 24 | Quick Helper (Hızlı Yardımcı) | Yardımcının hızı 2,4 yerine 3,4; tuzakta 11 yerine 8 sn | 1000 |
| 25 | Squid Waters (Kalamar Suları) | Kuzeye iskele, oyuncunun kayığı, açık su, kalamar tezgâhı ve alıcıları | 1500 |
| 26 | Bigger Hold (Büyük Ambar) | Kayık 8 yerine 14 kalamar taşır | 1100 |
| 27 | Faster Oars (Hızlı Kürekler) | Kayık hızı 3,8 yerine 5,2 | 1500 |
| 28 | Bright Lantern (Parlak Fener) | Toplama süresi 0,65 ile çarpılır; fener büyür | 1900 |
| 29 | Squid Cashier (Kalamar Kasiyeri) | Kalamar parasını toplar | 2300 |
| 30 | Deckhand (Tayfa) | İkinci kayık kendi başına avlanıp tezgâha boşaltır (seferde 8) | 2800 |
| 31 | Deckhand's Net (Tayfa Ağı) | Tayfa seferde 16 kalamar getirir, bir atışta 2 toplar; kayığa ağ ve sandık gelir | 3200 |
| 32 | Outboard Motor (Tayfa Motoru) | Tayfanın hızı 2,8 yerine 4; atış 5 yerine 4 sn | 3500 |
| 33 | Seaside Restaurant (Sahil Restoranı) | Güneyde teras, 3 masa, mutfak, turist teknesi, hesap | 5500 |
| 34 | Chef (Aşçı) | Yemeği 3,5 yerine 0,8 sn'de pişirip servis rafına (4 tabak) koyar | 3500 |
| 35 | More Tables (Daha Çok Masa) | 3 yerine 6 masa; konuk yaklaşık 4 sn'de bir, tek tek gelir | 4200 |
| 36 | Terrace Lights (Teras Süsleri) | Konuk 4 yerine 2,6 sn'de bir gelir; teras süslenir | 5000 |
| 37 | Restaurant Cashier (Restoran Kasiyeri) | Hesapları toplar | 5500 |
| 38 | Waiter (Garson) | Raftaki tabakları birer birer masalara götürür | 6000 |
| 39 | VIP Guests (VIP Konuklar) | VIP konuklar gelmeye başlar; yemeklerini yalnız sen pişirip götürürsün | 6500 |
| 40 | Bigger Tray (Büyük Tepsi) | Garson iki tabak alıp iki masaya sırayla uğrar | 7000 |
| 41 | Quick Waiter (Hızlı Garson) | Garsonun hızı 1,5 yerine 2,2 | 7500 |
| 42 | Shipyard (Tersane) | Balık iskelesinden güneye güverte, vinç ve suda geminin kaburgaları | 13000 |
| 43 | Steamer Hull (Gövde) | Vapurun gövdesi yukarıdan suya iner | 11000 |
| 44 | Steamer Cabin (Kamara) | Salon ve kaptan köşkü yerine oturur | 18000 |
| 45 | Steamer Funnel (Baca) | Baca gelir; ışıklar yanar, duman çıkar, düdük çalar | 25000 |

Altın bine kadar olduğu gibi, sonrası "k" ile yazılır (1.5k, 12.3k) ve hep aşağı yuvarlanır
(`Scripts/GoldText.cs`). Bin ve üstü fiyatlar yüzün katı tutulmalıdır.

Oyunun bütün yazıları İngilizcedir; bu belge ve kod yorumları Türkçedir.

Oyuncuya sayı olarak yalnızca altın gösterilir: sepet ve tezgâh sayaçları yoktur, açıklamalar miktar
söylemez. Tablodaki sayılar geliştirici içindir.

Ekran sade tutulur: altın sayacı, tek satır görev, yükseltme etiketleri ve bekleyen paranın
tutarı (o tezgâhın kasiyeri yoksa) görünür. Kazanç yazıları, konuşma balonları, çalışan adları ve yükseltme
bildirimleri yoktur. Geçici yazı yalnızca bir iş yapılamadığında ("Basket full!", "Hold full!")
ve oyunun başındaki hareket ipucunda çıkar. Hiçbir bölgenin adı yerinde yazmaz: açılacak yerde yalnızca eski
kazıklar durur, yapım sırasında ve ufukta da yazı yoktur.

## Levrek Koyu

- Sepet ortaktır; her tezgâh yalnızca kendi balığını alır. Altın ortaktır.
- Levrek sürüsü her 4 balıkta koydaki başka bir noktaya yüzer (güney ucu, güney kenarı, doğu kenarı).
- Levrek 4 altın, tutması 2 saniye. Alıcılar 13–16 saniyede bir batıdan gelir.
- Levrek parasını Levrek Kasiyeri'ne kadar oyuncu kendisi toplar; sardalya kasiyeri levreğe bakmaz.
- Yükseltme noktası tek yerde (güvertenin ortasında) sırayla belirir ve koy bitmeden görünmez. Levrek Teknesi
  jetinin doğusunda yanaşır, güneydeki sularda avlanır. Fiyatlar ve etkiler `Data/HarborConfig.asset` içindedir;
  sayıları orada değiştirin, koddaki varsayılanları değiştirmek var olan asseti güncellemez.

- Altın Levrek (`Scripts/GoldenBass.cs`): yükseltmeden 5 sn sonra ilk kez, sonra 18–30 sn arayla belirir ve
  13 sn kalır. Sepette yer varken levrek halkasında tutulan ilk balık ödülü verir; yetişilmezse kaçar.
  Küçük bir yardımdır: yakalayınca +30 altın, günlükte tek seferlik 100 (`speciesReward`); ikisi birlikte yükseltmenin
  bedelini (200) ya da sıradakini (250) çıkarmaz. Günlükteki öteki nadir türler bundan pahalıdır (zor bulunurlar).

## Yengeç Koyu

- Crab Cove noktası adanın batı kıyısında belirir; satın alınınca tahta yol ve güverte döşenir.
- Tuzak (`Scripts/CrabTrap.cs`): oyuncu turuncu halkada 0,8 sn durunca tuzak suya atılır; dolunca şamandıranın
  üstünde yengeç zıplar. Halkada 1 sn durunca yengeçler sepete girer, sığmayan tuzakta kalır; durmaya devam
  edilirse tuzak yeniden atılır.
- Yengeç 8 altın. Alıcılar 13–16 saniyede bir kuzeybatıdan gelir. Yardımcı (`Scripts/CrabHelper.cs`) oyuncunun
  sepetini kullanmaz; Bigger Crate ve Quick Helper ile geliştirilir. Pack Basket, Bigger Traps'ten hemen önce
  açılır ki dört büyük tuzağın yengeci tek seferde taşınabilsin.
- Oyuncu limandan batıya uzaklaştıkça kamera onu daha çok takip eder (`Harbor Camera` / `Far West`).
- Kaba hesaba göre yengeç bölümü yaklaşık 9–10 dakikalık para biriktirme ister (yürüme ve oyalanma hariç).

## Kalamar Suları

- Squid Waters noktası ana iskelenin kuzeybatısında belirir; satın alınınca Squid Dock döşenir.
- Kayık (`Scripts/Rowboat.cs`): iskele ucundaki mavi halkada durunca binilir, WASD ile sürülür, sudaki mavi
  bağlama halkasında durunca inilir. Kalamar sepete değil kayığın ambarına girer, inince tezgâha boşalır.
- Sürüler (`Scripts/SquidWaters.cs`, `SquidShoal.cs`): gündüz 3 koyu gölge (6'şar kalamar, 0,85 sn), gece 5 parlayan
  sürü (8'er, 0,5 sn) ve ara sıra dev kalamar (+170 altın; günlükte tek seferlik 400, sıradaki alımı çıkarmaz, günlükteki öteki nadir türler daha pahalıdır). Açık suyun sınırı şamandıralarla gösterilir.
- Kalamar 20 altın. Alıcılar 12–15 saniyede bir batıdan gelir. Tayfa Deckhand's Net ve Outboard Motor ile
  geliştirilir. Denge: tayfanın kazancı her aşamada yengeç yardımcısının üstünde olmalıdır (kaba benzetim:
  yengeç 125 → 170 → 230, tayfa 220 → 370 → 450 altın/dk).
  Tayfa gece oyuncu gibi daha çabuk toplar (atış süresi ×0,6, `deckhandNightFactor`); Bright Lantern yalnız oyuncuya
  yarar.
  Kaba hesaba göre bölge yaklaşık 13 dakikalık para biriktirme ister (Play modunda ölçülmedi).
- Fiyat düzeni (bütün bölgeler, hiç çiğnenmez): yeni bölge/işletme açılışı pahalıdır; yeni çalışan, masa ve kapasite
  orta fiyatlıdır; hız ve taşıma gibi küçük geliştirmeler etkisine göre ucuz ya da ortadır. Açılıştan sonraki ilk
  geliştirmeler belirgin biçimde ucuzdur, fiyatlar giderek artar ve sona doğru açılış fiyatını geçer. Hiçbir geliştirme
  için bekleme 4–5 dakikayı geçmemelidir (kaba tahmin: oynarken en uzun tek bekleme yaklaşık 4 dakika).
- Otomatik gelir dengesi: çalışanlar yükseltmelere belirgin biçimde yardım eder ama oynamanın yerini tutmaz. Oynarken
  gelirin kabaca %40–60'ı (vinçle gemi parası biriktirirken %30'a yakını) çalışanlardan gelir; hiç oynamadan beklemek
  1,7–3,5 kat uzun sürer. Her şey açıkken hiç oynamadan gelen para dakikada yaklaşık 1.800 altındır. Bu yalnız
  sayılarla kurulur, oyunda bunu denetleyen bir koşul yoktur. Bütün oyun için para biriktirme süresi kabaca 1 saattir
  (kaba hesap; Play modunda ölçülmedi).
- Bölgeyi kaldırmak gerekirse: `*.Squid.cs`, `Rowboat.cs`, `SquidWaters.cs`, `SquidShoal.cs`, `Deckhand.cs` ve diğer
  dosyalardaki kalamar ekleri; son commit (`e43735c`) bu bölge olmadan hâlidir.

## Sahil Restoranı

- Seaside Restaurant noktası evin önünde belirir; satın alınınca güneydeki eski avlu kalkar, teras döşenir ve ev
  tente ile tabela alır. Ada büyütülmez.
- Konuk (`Scripts/RestaurantTable.cs`) turist teknesinden gelir, yemeğinin resmi başının üstünde döner. Siparişi
  45 sn pişirilmezse cezasız gider.
- Konuklar bütün teras için tek sıradan, teker teker boş bir masaya gönderilir (`Restaurant.WelcomeGuests`):
  başta üç kişilik gruplar yaklaşık 17 sn'de bir (konuklar 1,2 sn arayla gelir; dakikada yaklaşık 10 konuk),
  altı masayla tek tek 4 sn'de bir, süslerden sonra 2,6 (`HarborConfig`: `guestInterval`, `startGuestGroup`,
  `groupGapSeconds`, `tablesGuestInterval`, `fullTerraceGuestInterval`). Sıra bilerek böyledir: aşçı, ek masalar,
  süsler, kasiyer, garson (başlardaki durgunluğu süsler çabuk kırsın diye).
- Mutfak (`Scripts/Restaurant.cs`): turuncu halkada durunca pişirilir; malzeme beklenmez, konuk hangi balığı isterse o yapılır.
  En çok 2 tabak taşınır, masaya yaklaşınca servis edilir. Yemek: sardalya 25, levrek 55, yengeç 85, kalamar 120.
- Tabaklar elde tutulur (`Scripts/CarryPose.cs`): animasyondan sonra kollar tabakların altına uzatılır; balıkçı ve
  garson aynı pozu kullanır.
- Kaba hesaba göre bölge, restoran alındıktan sonra yaklaşık 16-20 dakikalık para biriktirme ister; garson altı masalı
  terasta gelen konukların tek tabakla yaklaşık dörtte birine, tepsiyle beşte ikisine, hızlanınca yarıdan fazlasına
  yetişir, kalan servis oyuncuya kalır. Play modunda ölçülmedi.
- Bölgeyi kaldırmak gerekirse: `*.Restaurant.cs`, `Restaurant.cs`, `RestaurantTable.cs`, `Waiter.cs`,
  `TourBoat.cs` ve diğer dosyalardaki ekler; restoran öncesi klasör yedeği
  `C:\Users\musta\Backups\Tidebound-restoran-oncesi_2026-12-03_200533`.

## VIP konuk

- VIP Guests yükseltmesi (garsondan sonra, 6500) alınınca yaklaşık 40 sn'de bir takım elbiseli, evrak çantalı bir iş adamı gelir ve boşalan ilk
  masaya oturur (`Scripts/VipGuest.cs`; başında dönen altın yıldız, ayağında altın halka; iki ayrı kişi sırayla).
- Yemeğini yalnız oyuncu pişirip götürür: aşçı ve garson karışmaz. VIP beklerken mutfak penceresinde önce onun yemeği
  pişirilir. 30 sn içinde pişirilmeye başlanmazsa cezasız gider.
- 1.000 altın öder (`vipGold`, `vipInterval`, `vipPatienceSeconds`, `vipFirstDelay`). Hepsine yetişilirse restoran
  evresinde oynayarak gelir dakikada yaklaşık 4.000 olur (kaba hesap; Play modunda ölçülmedi). Beklerken gelen para
  değişmez.

## Karakterler

- Oyuncu dışındaki herkesin ayrı görünümü vardır: ten, saç, sakal, şapka, gözlük, kıyafet ve boy/en
  (`Editor/Townsfolk.cs` liste, `Editor/TownsfolkLook.cs` üretim). Meshler `Meshes/Npc*`, renkler `Textures/npc_*`.
- Alıcı ve turist teknelerindeki müşteriler de birbirinden farklıdır (`HarborModels.CustomerDetails`).

## Tersane ve vapur

- Restoran zinciri bitince Shipyard noktası balık iskelesinde belirir. Sonraki üç nokta tersane güvertesindedir.
- Gemi yalnızca parayla, parça parça kurulur; taşınan malzeme yoktur (`Scripts/SteamerBuild.cs`, modeller
  `Editor/TideboundSceneBuilder.Ship.cs`).
- Her aşama gözün önünde parça parça kurulur: kaburgalar (tersane bitince, kendiliğinden), gövde tahtaları, kamara
  duvarları ve baca plakaları tek tek gelip oturur. Aşama tek meshtir; yapım sırasında yalnız parçaların köşeleri
  oynatılır. Tak sesi kodla üretilir (`SoundSynth.Knock`).
- **Ufuk adasına yolculuk (1. adım).** Baca bitince tersane güvertesinde gemiye bakan kenarda parlayan bir halka belirir; ekranda "Press E to sail" ipucu ve halkanın üstünde E tuşu görünür. Halkada E'ye basınca oyuncu gemiye atlar (yürüme kapanır, kamera uzaklaşıp gemiyi izler), düdük çalar ve gemi kendi kendine rotayı izler: rıhtımdan doğuya, doğu sularından kuzeye, adanın küçük iskelesine kuzeye bakarak yanaşır (≈57 birim, ≈23 sn; arkasında köpük izi, bacadan duman). Oyuncu iskeleye iner; adanın iskelesi ve üst yüzeyi baştan sona yürünebilir (kenarlardan 0,55 içeride durulur, suya düşülmez; adada yalnız fener engeldir, ağaçlar kaldırıldı) (tepede zemin 0,5 yükselir). İskele ucundaki halkada yine E ile eve dönülür (gemi kıçtan açılıp döner, rıhtıma bakışı geri alır). Gemi sardalya alıcısının su yolunu keser; gemi bekletilmez, alıcı tekne bekler: E'ye basınca sardalya alıcısı olduğu yerde saklanıp donar, yolculuk bitince (adaya varınca, eve dönerken yine biniş başlayınca eve varana kadar) kaldığı yerden sürer. Yön rotanın ilerisine bakılarak yumuşak okunur; biniş ve iniş kısa, düşük sıçrayışla yürüyüş animasyonuyla yapılır. Ev adası yolculukta çalışmaya devam eder. **Sesler:** evden uzaklaştıkça limanın sesleri (tabak, tekne motoru, martı, kuş, müşteri sesi, şamandıra çanı, uzak düdük, cırcır böceği, adım sesleri, vinç tak sesleri, balık ve aktarma sesleri) rotadaki uzaklığa göre yumuşakça kısılır (evden 3 birimden yakınken tam, 30 birimden uzakken sessiz); adada yalnız dalga sesi, para sesi ve yolculuğun kendi sesleri (vapurun düdüğü, görev çınlamaları) kalır; eve yaklaşırken aynı eğriyle yavaşça geri gelir (`HarborAudio.Home`, ShipVoyage ayarlar). **Ufuk feneri** şimdilik sönüktür: lamba camı koyu, gece parıltısı ve dönen hüzme yok (yakmak için `TideboundSceneBuilder.HorizonLighthouseLit = true`). Adada henüz yapılacak bir şey yok; akvaryum ve açık deniz türleri sıradaki adımlardır. Kayıtta oyuncu ya da gemi konumu saklanmaz; her açılışta ev rıhtımında başlanır.

## Ağlı vinç (gemi parasını biriktirme)

- Tersane bitince yürüyüş yolunda vinç ve halkası açılır (`Scripts/NetCrane.cs`, model
  `Editor/TideboundSceneBuilder.Crane.cs`). Halkada durunca ağ suya dalar.
- Ağ dolunca **E** tuşuna art arda basılır; yaklaşık 3 sn kesintisiz basış gerekir (`craneHaulSeconds`). Basış kesilir
  ya da yavaş kalırsa balıklar kaçar.
- Sepetteki boş yer dört türe eşit paylaştırılır (Pack Basket ile 4'er). Her balık kendi tezgâhına tek tek dizilir ve
  alıcı gelince satılır; vinç balığı önce ve pahalı satılır: sardalya 60, levrek 120, yengeç 180, kalamar 240
  (`crane*Gold`). Gelen alıcı bekleyen vinç balığının hepsini alır; para o tezgâhın yığınına (kasiyerle altına) gider.

## Yol gösterme

- Üstte görev satırı, altında "şimdi ne yapmalı" satırı vardır (`HarborProgression.WhatNow`). Bölgelerin ilk turunda
  görev satırı adımı kendisi anlattığı için alt satır gizlenir.
- Günlük ödülü, ilk iki Altın Levrek ve dev kalamar alttaki bildirimle anlatılır (`HarborProgression.Explain`).

## Kayıt

Oyun kendiliğinden saklanır (`Scripts/HarborSave.cs`, PlayerPrefs; WebGL'de tarayıcıda kalır): her satın almada,
5 sn'de bir ve oyun arka plana geçince ya da kapanınca. Saklananlar: altın, yükseltmeler (adlarıyla), sepet, tezgâh
ve para yığınları, ilk tur sayaçları, balık günlüğü, ufkun gösterildiği ve günün saati. Konuklar, yoldaki tekneler,
tuzakların doluluğu ve oyuncunun yeri saklanmaz; kayıktaki kalamar tezgâha sayılır. Yüklerken yükseltmeler sessizce
ve animasyonsuz uygulanır (`Harbor.Restoring`, `PierExpansion.BuildNow`, `AutoFishingBoat.ActivateDocked`).
Editörde baştan başlamak için: **Tidebound > Kayıtlı Oyunu Sil**. "Şuradan Başla" denemelerinden biri işaretliyken
kayıt ne okunur ne yazılır. Oyun içinde "yeni oyun" düğmesi henüz yok.

## Balık günlüğü

Sayfa başına bir yerin balıkları (Pier Shallows, Sea Bass Cove, Rocky Shore, Night Waters; Open Sea ve Deep Sea
ufuk adasıyla açılacak, şimdilik kilitli), sayfada 4 tür (toplam 24): ilki başlangıç balığı (ilk yakalamada kendiliğinden işlenir, ödülsüz), kalan üçü nadir.
Her yakalama `Harbor.Landed` olayını tetikler (olta, tuzak, kayık, yardımcılar, tayfa); `HarborJournal` o sayfadan
henüz bulunmamış bir nadir türü `rareFindChance` + her kaçırılan yakalama için `rareFindPity` olasılıkla (en çok
`rareFindMax`) bulur. Altın Levrek ve Dev Kalamar rastgele çıkmaz, kendi olaylarıyla (`Harbor.FoundSpecial`) bulunur.
Bulunan türün altını `HarborConfig.speciesReward` (SpeciesId sırasıyla) günlükte karta tıklanınca bir kez verilir
(`Harbor.AddBonus`). Ekranda yazı çıkmaz: kıvılcım, ses, kitap düğmesinde ve sekmede kırmızı ünlem rozeti, altın
sayacında vuruş. Günlük açıkken oyun akar, yalnızca yürüme girdisi kesilir (`HarborPlayer.InputBlocked`).
Bulunan türler ve şans birikimi oyun kaydıyla saklanır.

Simgeler 3B modelden bir kez resme çekilir (`Editor/JournalArt.cs`): çoğu türün modeli kodla kuruludur; Deniz Çipurası,
Köpekbalığı, Vatoz ve Balina CC0 Quaternius modellerinden (`Assets/ThirdParty/Quaternius/FishPack`). Oyunda 3B model
yoktur, simgeler `Textures/Journal/` altındaki şeffaf PNG dosyalarıdır. Arayüz `TideboundSceneBuilder.Journal.cs`
içinde kurulur; fare tıklamaları için sahneye bir `EventSystem` ve tuvale `GraphicRaycaster` eklendi.

## Gece ve gündüz

Döngü yaklaşık 4 dakikadır: 130 sn gündüz, 24 sn gün batımı, 80 sn gece, 20 sn şafak. Ayarlar sahnedeki `Liman`
nesnesinin `Day Night Cycle` bileşenindedir; `Start At` ile döngünün istenen anından başlanır (0 sabah, 0,7 gece).
Gece fenerler, pencere, ampul dizileri, tekne lambaları ve şamandıralar yanar; ateş böcekleri ve
cırcır böcekleri çıkar. Işık lekeleri `Shaders/Glow.shader` ile çizilir; gerçek ışık yalnızca oyuncudadır.

## Akvaryum parası ve görevler

Ziyaretçilerin bilet parası kapının yanında tepe olarak birikir (`Scripts/GoldHeap.cs`): altın arttıkça tepe büyür,
oyuncu yanına gelince paralar sepete yağar ve büyük tepeyi toplamak daha uzun sürer (en çok 4,5 sn). Tepe en fazla
`aquariumPileMinutes` dakikalık gelir tutar. Toplarken tezgâhlardaki para sesi art arda çalar. İlk adadaki tezgâhların parasını kasiyerler topladığı için onlar aynı kaldı.

Görev panosu (`Scripts/FishOrders.cs`) bütün dalış balıkları bulunana kadar yalnız kilit yazısını gösterir. Görev
geçilemez ya da değiştirilemez; avlanmadan ödülü almak isteyen ödüllü reklam izler, ardından yeni görev asılır. Reklamla alım 5 dakikada birdir
(`missionAdCooldownSeconds`; yalnız oyun süresi sayılır, kalan süre kayda yazılır); avlanarak bitirmek sınırsızdır. Reklam şimdilik
yer tutucudur (`Scripts/RewardedAd.cs`). Ödül, istenen balıkların sabit ödüllerinin toplamıdır; akvaryumun yarım dakikalık
bilet gelirinin altına düşmez (`missionRewardFloorMinutes`), böylece görev ileride de katkı olarak kalır. Denizaltı alındıktan ve derin denizde en az beş tür bulunduktan sonra her görev
rastgele bir bölgeden gelir (dalış ya da denizaltı, bir görevde ikisi karışmaz); hangisi olduğu panoda ve pencerede yazar.

## Akvaryumun kurulma sırası

Salonla birlikte meydan ve sol kanat gelir; sonra sırayla Rock Pool avlusu, Coastal Pool avlusu, sağ kanat ve arka
bölüm kurulur. İki havuz ayrı bölümdür: biri bitmeden öteki yapılmaz.

## Dalış dükkânı (Dive Shop)

Girişin sağında "Dive Shop" tabelalı tezgâh ve ekipman rafı durur (`Editor/GrandAquariumArt.cs`); akvaryum açılınca yanında bir
halka belirir (`Scripts/DiveShop.cs`, `Editor/TideboundSceneBuilder.Shop.cs`). Halkasında **E** menüyü açar. Menüde solda dalgıcın ya
da denizaltının resmi ve toplam seviyesi, sağda yükseltmeler vardır. Dalıcı ve denizaltı ayrı sekmelerdedir;
denizaltı sekmesi denizaltı hazır olunca açılır. Fiyatlar `HarborConfig` içindedir.

| Dalıcı (10k / 30k / 80k) | Seviye 0 → 3 |
|---|---|
| Harpoon Power | vuruş 1 → 1,5 → 2 → 3 |
| Quick Reload | dolum 1,4 → 1,15 → 0,95 → 0,8 sn |
| Flippers | yüzme hızı +%0 → 15 → 30 → 45 |
| Silent Diver | balığın fark etme mesafesi %100 → 85 → 70 → 55 |

| Denizaltı (50k / 150k / 350k) | Seviye 0 → 3 |
|---|---|
| Sub Harpoon | vuruş 1 → 1,5 → 2 → 3 |
| Engine | 12 → 14 → 16 → 18 m/sn |
| Headlight | menzil 38 → 46 → 55 → 65 m, daha geniş huzme, daha az sis |
| Sonar (tek seviye, 150k) | yakalanmamış en yakın balığın yönü ve uzaklığı; saklanan fener balığını göstermez |

## Yeni nokta gösterimi

Yeni bir satın alma noktası belirince kamera ona 1,5 saniyelik bir bakış atar ve adını yazar (`Scripts/PadSpotlight.cs`;
ana limandaki yükseltmeler ve akvaryum satışları). Oyun durmaz, kontrol oyuncuda kalır. Oyuncu noktanın dibindeyse
yalnız ad yazılır. Kayıttan gelen noktalar gösterilmez.

## Deniz feneri

Ufuk adasındaki fener başta sönüktür. Üç kademesi akvaryumun satış sırasındadır: sırası gelince fenerin sağında satın
alma noktası belirir ve o alınmadan sıradaki satış açılmaz (aynı anda yalnız tek nokta görünür). Sağ kanatta sıra:
Night Waters, Jellyfish Sanctum, Lighthouse Lamp, denizaltı, Lighthouse Lens, Midnight Waters, The Trench, Grand Beacon,
Deep Sea Abyss. Kademeler: Lighthouse Lamp (400k, ziyaretçi ve gelir +%20), Lighthouse Lens (550k, toplam +%40), Grand Beacon
(1,2M, toplam +%70). Fiyatlar ve oranlar `Data/HarborConfig` içindedir (`lighthousePrices`, `lighthouseBonus`).
Işık `Scripts/LighthouseBeacon.cs` ile çizilir.

## Reklamla hızlı alım

Sol üstte dişlinin altındaki film düğmesi (ya da **R**) oyunu duraklatıp "Free Upgrade" penceresini açar; ödüllü reklam
izlenince sıradaki ana satın alma bedelsiz verilir (`Scripts/QuickUpgrade.cs`, arayüz `Editor/TideboundSceneBuilder.Quick.cs`).
Bekleme boyunca ikon sönüktür ve tıklanmaz (kalan süre gösterilmez; görev panosundaki reklam düğmesi de öyle). Yalnız
noktası açık olan şey verilir; balığı yakalanmamış tank ve akvaryum binası verilmez. Alımlar arası 10 dakikadır
(`skipAdCooldownSeconds`), yeni oyunda ilk teklif 3 dakika sonradır (`skipAdFirstSeconds`); ikisi de oyun süresidir ve
kayda yazılır. Düğme reklamı doğrudan başlatmaz: CrazyGames, reklam isteme düğmesinin oynanış ekranında durmasını
yasaklar. Reklam boyunca oyun durur ve ses kesilir.

## CrazyGames bağlantısı

SDK `Assets/CrazySDK`, `Assets/Plugins/crazySDK.jslib` ve `Assets/WebGLTemplates/CrazyGames` altındadır
(sdk.crazygames.com'daki resmi paket; `Demo` klasörü alınmadı). Oyun tarafı `Scripts/Platform.cs` arayüzünü görür,
gerçek çağrılar `Platform/CrazyGamesPlatform.cs`'dedir: ödüllü reklam (gösterilemezse ödül yok, bekleme de başlamaz),
oynanış başladı/durdu bildirimi, sitenin ses kapatma ayarı ve kayıt (SDK Data). `Scripts/PlatformLink.cs` site hazır
olana kadar "Loading..." perdesi gösterir; 8 saniyede cevap gelmezse oyun sitesiz açılır. Masaüstü sürümünde SDK
çalışmaz, reklam yerine yer tutucu ekran çıkar.

- **Basic Launch:** reklam yoktur ve işe yaramayan reklam düğmesi red sebebidir; `Data/HarborConfig.asset` içinde şu an
  `adsEnabled: 0` (iki reklam düğmesi ve R satırı yoktur). Full Launch'ta 1 yapıp sahneyi yeniden kurun.
- **Yükleme:** WebGL şablonu olarak `CrazyGames` seçilir. SDK'nın site kilidi oyunu crazygames.com ve localhost
  dışında dondurur; başka yerde yayınlanacaksa alan adı `CrazySDK/Resources/CrazyGamesSettings.asset` listesine eklenir.
- Gönderim formunda "Progress Save" açılır.
- **Renkler:** tarayıcı renk yönetimi yaptığı için geniş renkli ekranlarda web sürümü editörden soluk görünür. Web şablonu
  (`Assets/WebGLTemplates/CrazyGames/index.html`) oyun alanının doygunluğunu CSS ile artırır
  (`#unity-canvas` → `filter: saturate(1.25)`). SDK güncellenip şablon değişirse bu satır yeniden eklenir.

## Ayarlar menüsü

Esc, P ya da sol üstteki dişli menüyü açar ve oyunu duraklatır: genel, efekt ve ortam sesi; tam ekran, gölgeler;
dalış kamerasında fare hızı ve yukarı-aşağı çevirme; tuş listesi; Resume ve Quit Game. Tercihler oyun kaydından ayrı
saklanır (`Scripts/GameSettings.cs`, menü `Scripts/SettingsMenu.cs`). Günlük ya da görev penceresi açıkken Esc onları
kapatır.

## Final

Akvaryum dolup Grand Beacon alınınca, oyuncu adadayken birkaç saniye sonra bir kez oynar: hava akşama döner,
havai fişekler patlar, kamera adayı dolaşır ve kutlama kartı gelir (Space/E atlar, Keep Playing oyuna döner).
`Scripts/FinaleShow.cs` ve `Scripts/Fireworks.cs`; kamera noktaları `Editor/TideboundSceneBuilder.Menu.cs` içinde.

## Sesler ve canlılar

Balık yakalama sesi proje sahibinin verdiği `ThirdParty/Pixabay/water-splash-46402.mp3` dosyasıdır (kaynak notu
`ThirdParty/LICENSES.md` içinde). Servis edilen tabağın sesi yine proje sahibinin verdiği kaydın kırpılıp
yükseltilmiş kopyasıdır (`ThirdParty/Pixabay/plate-on-table.wav`). Sudan zıplama sesi kodla üretilmiş
`Audio/FishSplash.wav` dosyasıdır. Akvaryum
çeşmelerinin su sesi proje sahibinin verdiği kaydın döngüye çevrilmiş parçasıdır
(`ThirdParty/Pixabay/small-fountain-loop.wav`; yaklaşınca duyulur). Diğer
sesler `Scripts/SoundSynth.cs` ile çalışma anında üretilir: dalga, martı, kuş cıvıltısı, cırcır böceği, tekne
motoru ve kornası, gemi düdüğü, şamandıra çanı, müşteri konuşması ve adımlar.

**Karışım:** Bütün yükseklikler ve sıklıklar `Scripts/SoundMix.cs` içindedir. Her sesin duyulacağı güç dB olarak
yazılır ve dosyanın ölçülen gücüne göre kazanca çevrilir; sıralama ödüller, oyuncunun eylemleri, yakındaki olaylar,
canlılar, fon şeklindedir. Genel düzey `Liman/Sesler` nesnesindeki `Volume` ayarıdır; oyuncunun ayarları bunun
üstüne uygulanır.

Canlılar: uçan ve konan martılar, yengeçler, kelebekler, yelkenliler, baca dumanı, sallanan ağaçlar, zıplayan
balıklar.

## Ayarlar

Bütün sayılar `Data/HarborConfig.asset` içinde. Sahne yeniden kurulsa da bu dosya korunur.

Sardalya her zaman 1 altın, levrek 4, yengeç 8, kalamar 12 altındır. Alıcı tekneler 13–15 saniyede bir gelir.

**Müşteri alımı:** iki balıkta da miktar rastgeledir ve tezgâhtakini geçemez. Müşteri bazen hepsini alır
(`buyAllChance`, 0,25), yoksa tezgâhın en az `smallestBuyShare` (0,2) oranını. Alım stokla orantılı olduğu için
balık durmadan yığılmaz. Yalnız kalamar müşterisi daha az alır, tezgâh boş kalmasın diye: hepsini alma
olasılığı `squidBuyAllChance` (0,1), alt sınır `squidSmallestBuyShare` (0 = en az 1 balık). Diğer üç balık değişmedi.

## Menü

- **Sahneyi Yeniden Kur**: sahneyi koddan sıfırdan üretir (elle yapılan sahne değişiklikleri kaybolur).
  `Tidebound` dışında kaydedilmemiş asset varsa hiçbir şey yazmadan durur.
- **Referansları Kontrol Et**: açık sahnede boş referans ve eksik script arar.
- **Test - Yengeç Koyu'ndan / Kalamar Sularından / Restorandan / Tersaneden Başla** (biri işaretlenebilir): işaretliyken
  Play'e basınca o bölge dahil her şey alınmış, ilk yükseltmeye yetecek altınla ve balıkçı orada başlanır;
  restoranda tezgâhlar dolu gelir. Yalnızca editörde çalışır; baştan oynamak için işareti kaldırın.
- **Akvaryum Bölümünden Başla** (alt menü, satış sırasıyla 17 satır): seçilen satıştan hemen önce başlar; öncekiler alınmış
  ve dolu, o satışın balıkları yakalanmış, fiyatı cebindedir. Rock Pool, Coastal Pool ve Night Waters seçilince o
  bölümün yapımı açılışta izlenir.
- **Test - Finalden Hemen Önce (Son Satın Alma)**: her şey alınmış, yalnız Grand Oceanarium eksik; altın hazır ve
  balıkçı satın alma noktasının yanında başlar.
- **Test - 10k Altın Ekle**, **Test - Geceye Geç** ve **Test - Final Kutlamasını Oynat**: yalnızca Play sırasında.

## Oyuncu karakteri

Oyuncu, KayKit Rogue karakterinden kodla üretilen bir balıkçıdır: sarı yağmurluk, denizci şapkası, kır sakal.
Görünüm `Editor/FishermanLook.cs` içindedir; sahne kurulurken `Meshes/Fisher*.asset`,
`Textures/fisher_palette.png` ve `Materials/Fisher.mat` yeniden yazılır. Özgün FBX değişmez, iskelet ve
animasyonlar aynıdır.

## Üçüncü taraf assetler

KayKit (Kay Lousberg, CC0 1.0), `Assets/ThirdParty/KayKit/` altından yalnızca okunur: Rogue karakteri ve
dokusu, Idle_A / Walking_A animasyonları, Forest Nature Pack ağaç, çalı, ot ve kaya modelleri.
Ayrıntılar: `Assets/ThirdParty/LICENSES.md`.
Yazı tipi: projedeki Liberation Sans (SIL OFL) dosyasından üretilen sabit TMP fontu.
Quaternius (CC0 1.0): `Assets/ThirdParty/Quaternius/FishPack` içinde Fish1, Shark, Whale ve Manta ray; yalnızca günlük simgelerini
çizmek için okunur.
Diğer modeller, görseller ve sesler bu klasördeki kodla üretilir (iki WAV dosyası da öyle üretilmiştir).
