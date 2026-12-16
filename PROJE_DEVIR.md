# Rotate Carve · Sır Altı — proje devir notları

**16 Aralık 2026** · Unity **6000.4.0f1** · Git **d416167** · Oynanabilir üç bölümlük prototip

## Yeni sohbete buradan başla

Aşağıdaki metni yeni sohbete yapıştırıp bu dosyayı ekleyebilirsin.

> Rotate Carve projesinde kaldığımız yerden devam edelim. Önce PROJE_DEVIR.md dosyasını oku. Çalışma klasörü /Volumes/Resources/projects/rotate-carve. Projenin güncel Git durumunu ve ilgili C# dosyalarını kontrol et. Tasarım referansımız son seçtiğim çembersiz ince cam sileceği sürümü. Sabit pivot, sabit yarıçap, iki yönde sürükleme, benzersiz 360° ilerleme, karşılıklı engelleme ve kazıyarak tabloyu açma temel mekanikler. Eski konseptlerle karıştırma. Türkçe yanıt ver. Bir sonraki isteğimi bu temel üzerinden uygula.

| Hızlı erişim | Değer |
|---|---|
| Unity projesi | `/Volumes/Resources/projects/rotate-carve` |
| Oyun sahnesi | [Assets/RotateCarve/RotateCarve.unity](Assets/RotateCarve/RotateCarve.unity) |
| Kural ve bölüm kodu | [Board.cs](Assets/RotateCarve/Scripts/Board.cs) |
| Oyun akışı, ekran ve girdi | [RotateCarveGame.cs](Assets/RotateCarve/Scripts/RotateCarveGame.cs) |
| Çalışan HTML referansı | [Cembersiz.html](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/Cembersiz.html>) |
| Unity görselleri | [Birinci bölüm, kısmen kazınmış](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/RotateCarve-Unity.png>) · [Üçüncü bölüm, zincirli](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/RotateCarve-Unity-Level3.png>) |
| Yerel macOS oynatıcısı | [RotateCarve.app](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/RotateCarve.app>) |
| Kısa kurulum notu | [README.md](README.md) |

**Ne kadar ilerledik?** Unity aktarımı yapıldı. Üç bölüm de çözüm rotalarıyla doğrulandı. Son kullanıcı tercihi ince cam sileceği. Sıradaki oyun özelliği henüz belirlenmedi. Bu dosyanın sonunda yer alan geliştirme önerileri açık iş emri sayılmaz.

**Kaynak önceliği.** Yeni bir değişiklik talep edilirse kullanıcı isteği belirleyicidir. Güncel teknik davranış için hedef depodaki kaynak kodunu, tasarım karşılaştırması için `Cembersiz.html` dosyasını kullan. Bu metin yukarıdaki commit’in anlık kaydıdır. Bağıl dosya bağlantıları depo kökünden çalışır. Mutlak bağlantılar bu Mac’e özeldir. Başka bir bilgisayarda kod ve görseller için ayrıca proje deposuna ve LFS dosyalarına erişim gerekir.

## 1. Oyuncunun deneyimi ve alınan kararlar

Oyuncu, ahşap çerçevedeki eski, açık krem boya katmanını tek ucundan sabitlenen ince sileceklerle kazır. Bir sileceği sürükleyerek başka birine yol açar, dönüşünü tamamlar ve altında beliren tabloyu keşfeder. Bulmaca, sileceklerin birbirine takılmasından ve doğru hareket sırasını bulmaktan doğar. Görsel ödül, ayrılan boya ve giderek tanınan tablodur.

- Kullanıcının özellikle sevdiği his, sabit mesafeli bir ucun pürüzsüz biçimde dönmesiydi. Mekanikle uyumlu, gündelik hayattan anlaşılır bir nesne istendi. Dönüş serbestçe iki yönlüdür. Pivot ve uzunluk değişmez.
- Son seçim, metal omurgalı, ince uzun cam sileceğidir. Seçili parça altın sarısı, diğerleri turkuaz, temas edenler kısa süreli kırmızı/turuncu görünür. Parça seçimini belirgin tutarken etraftaki kesik çemberleri, ilerleme yaylarını ve tur sonu halka efektini kaldırdık.
- Desensiz, hafif çatlamış, kenarları yer yer kalkmış krem boya kullanılmalı. Kullanıcı yüzeyde derinlik istedi, çiçekli veya çizgili duvar kâğıdı desenini istemedi. Kırık kenar, ince gölge ve düşen parçalar önemli.
- İlk keşiflerde top, kol ve tam hizalanınca girilen delik vardı. Daha sonra delikler kaldırıldı ve tam turda parçanın kaybolması seçildi. Şu an top, yuva, hedefe oturtma veya serbestçe gezdirilen bir kazıyıcı yok.
- Hungry Beaks, döner ahşap tren rayları, Carousel, telefon şarj cihazı ve başka günlük nesneler fikir aşamasında araştırıldı. Carousel beğenilmişti. Kazıma prototipinde kasatura ve saplı/sapsız ustura görünümleri de denendi. İki geri dönüşten sonra kullanıcı **çembersiz sileceği** Unity’ye taşıttı. Yöne göre eğilen model de geçmiş denemelere ait.
- Kullanıcı fikir ve modelleri görerek, mümkünse oynayarak karşılaştırıyor. Görsel değişikliklerde doğrudan açılabilir sürüm ve kısa önizleme yararlı. Önceki varyantları ayrı adlarda saklamak geri dönüşleri kolaylaştırır.

## 2. Açma ve oynama

1. Unity Hub’dan `rotate-carve` kökünü aç. Sürüm `6000.4.0f1 (8cf496087c8f)`. [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) sürüm kaynağıdır.
2. [OpenPuzzle.cs](Assets/Editor/OpenPuzzle.cs) editör oturumu başında tek, isimsiz ve değiştirilmemiş boş sahne varsa oyun sahnesini açmayı dener. Açılmazsa `Assets/RotateCarve/RotateCarve.unity` dosyasını aç.
3. Game görünümünde dikey oran seçip **Play** tuşuna bas. Arayüz ve oyun parçaları çalışma anında kurulur. Editörde Play öncesinde tüm UI’ı hiyerarşide görmemek normaldir.
4. Sileceği parmakla veya fareyle tutup vida çevresinde döndür. Boşluk tuşu sıradaki aktif parçayı seçer. Sol/sağ oklar 5° adımlarla döndürür. Basılı tutmada ilk tekrar yaklaşık 270 ms, sonraki tekrarlar 35 ms aralıklıdır.
5. Üstteki 1–3 düğmeleri seçilen bölümü baştan açar. Altta **Baştan**, **Ses açık/kapalı** ve **İpucu** vardır. Kazanınca ipucu yerini **Sonraki** düğmesine bırakır. Üçüncü bölümden **İlk tablo** ile ilkine dönülür. Yeni oturumda oyun ilk bölümden başlar.

### İlerleme nasıl hesaplanıyor?

Her silecek, başlangıç açısından itibaren ulaştığı en küçük ve en büyük açıyı `Low` ve `High` içinde saklar. Açı değerleri 0°/360° sınırında sıfırlanmaz. Giriş farkı `atan2(sin(Δ), cos(Δ))` ile sarılır, toplam aralık sürekli tutulur.

- Örnek olarak 120° saat yönünde git, 40° geri dön. Sayaç 120° kalır. Başlangıcın 30° ötesine ters yönde geçersen toplam 150° olur. Tam turu tek sürüklemede veya tek yönde bitirmek gerekmez.
- `Extent = High − Low`. Tamamlanan silecek için `Extent = 2π`. Bir silecek 360° kapsadığında çarpışmadan hemen çıkar, yaklaşık 0,29 saniyede küçülüp kaybolur. Sıradaki aktif parça seçilir. Derece alanı tamamlanan parçanın 360° değerini yeni seçime kadar gösterebilir.
- Üstteki sayı tamamlanan silecek adedidir. İlerleme çubuğu `Σ Extent / (silecek sayısı × 2π)` değerini gösterir. Örtüşen bölgelerde her silecek kendi açısına göre ilerler. Aynı boya parçasından tekrar döküntü çıkmaz.
- **Kazanma koşulu bütün sileceklerin tamamlanmasıdır.** Kare yüzeyin köşeleri fiziksel olarak erişilemez kalabilir. Son silecek bitince kalan boya otomatik kalkar ve tablonun tamamı görünür. Bu davranış bilinçli olarak prototipten taşındı.
- İlk tam tur, varsa zinciri kaldırır. Bu kural sabit vidalara bağlanan zincirin iki sileceği kalıcı olarak kilitlemesini önler. Zinciri ayrıca kesme işlemi yoktur.

## 3. Bölüm verileri ve doğrulanmış çözümler

Veri [Board.cs](Assets/RotateCarve/Scripts/Board.cs) içindeki `Board(int level)` kurucusunda. Oyun ekranı 1’den, C# dizileri 0’dan başlar. Aşağıdaki tablolarda silecek numaraları **1 tabanlıdır** ve dizideki sırayı izler. Oyunda parçaların üstünde numara yazmaz.

Koordinat alanı 320 × 320. Başlangıç sol üst köşe, X sağa, Y aşağıya doğru artar. Açı 0° sağa, 90° aşağıya bakar. Pozitif yön saatin yönüdür. Yapıcı derece alır, `Move` radyan alır. Her hücre `(pivot X, pivot Y, yarıçap, başlangıç açısı °)` biçiminde.

| Silecek | 1 · Yıldızlı Gece | 2 · İnci Küpeli Kız | 3 · Öpücük |
|---|---|---|---|
| 1 | (85, 94, 77, 118) | (100, 135, 83, 160) | (77, 81, 68, 140) |
| 2 | (235, 91, 76, 175) | (83, 235, 71, 148) | (164, 65, 56, 114) |
| 3 | (89, 232, 79, 176) | (222, 88, 78, 39) | (246, 94, 65, 199) |
| 4 | (228, 230, 82, 210) | (215, 229, 81, 148) | (78, 220, 69, 139) |
| 5 | — | — | (171, 248, 64, 159) |
| 6 | — | — | (243, 198, 67, 112) |
| Zincir | Yok | 1 ↔ 2, kontrol (196, 178) | 3 ↔ 6, kontrol (177, 144) |

### Test rotaları

`+` saat yönü, `−` saat yönünün tersi. Sayı silecek numarasıdır. Açısı belirtilmeyen adımda o parçayı tamamlanana kadar döndür. Bunlar doğrulanmış örnek çözümlerdir, tek çözüm oldukları iddia edilmiyor.

| Bölüm | Hazırlık | Tamamlama sırası |
|---|---|---|
| 1 | Yok | `−2 → +1 → −4 → +3` |
| 2 | Yok | `+3 → −1 → +4 → −2` |
| 3 | Önce 2 numarayı +120° döndürüp bırak | `−1 → +3 → +2 → +6 → −5 → +4` |

Üçüncü bölümdeki hazırlık hamlesi, başka bir sileceğe yol açma fikrinin en net örneğidir. [BoardChecks.cs](Assets/Editor/BoardChecks.cs) her tamamlama adımını 73 × 5° komutla sınar. Son komutlar tamamlanmış parçada etkisizdir. Hedef her zaman 360°’dir.

## 4. Unity mimarisi

Tek sahne, C# ve Unity UI (uGUI) kullanılır. HTML, tarayıcı, WebView veya çalışırken ağ bağlantısı gerekmez. Ana ad alanı `RotateCarve`. [Packages/manifest.json](Packages/manifest.json) içinde `com.unity.ugui 2.0.0` ve Unity’nin audio, imgui, imageconversion, screencapture, jsonserialize, ui modülleri bulunur. Proje Built-in Render Pipeline ve eski Input Manager ile kuruldu.

| Dosya | Sorumluluk ve değişiklik noktası |
|---|---|
| [RotateCarve.unity](Assets/RotateCarve/RotateCarve.unity) | Tek etkin build sahnesi. `Main Camera`, `EventSystem` ve `Rotate Carve` kökleri. Oyun bileşenindeki doku dizileri ve shader bağlantıları burada serileştirilmiş. |
| [RotateCarveGame.cs](Assets/RotateCarve/Scripts/RotateCarveGame.cs) | `Awake` ses ve arayüzü hazırlar. `Load` yeni tahta oluşturur. `Update` girdiyi okur. `Refresh` metinleri ve çubuğu, `LateUpdate → Render` görüntüyü günceller. |
| [Board.cs](Assets/RotateCarve/Scripts/Board.cs) | `Arm` durumu, seçim, çarpışma, açı aralığı, zincir, tamamlama ve ipucu. MonoBehaviour veya Unity fizik simülasyonu gerektirmeden test edilebilir. |
| [PaintMask.cs](Assets/RotateCarve/Scripts/PaintMask.cs) | Sektörleri ve kırık kenarları hesaplar. Çokgenleri tarama satırlarıyla tek kanallı maskeye yazar. |
| [Paint.shader](Assets/RotateCarve/Paint.shader) | `RotateCarve/Restoration`. Kaplama, tablo, gölge, kenar ve final kadrajını birleştirir. |
| [Chips.cs](Assets/RotateCarve/Scripts/Chips.cs) | `MaskableGraphic` üzerinde tek mesh ile boya parçaları, temas parlaması ve temiz alan takibi. |
| [CarveSound.cs](Assets/RotateCarve/Scripts/CarveSound.cs) | Kazıma, metal, çerçeve, zincir ve başarı seslerini kodla üretir. |
| [Pill.cs](Assets/RotateCarve/Scripts/Pill.cs) | Yuvarlak düğme, sayaç ve ilerleme çubuğunun UI geometrisi. |
| [OpenPuzzle.cs](Assets/Editor/OpenPuzzle.cs) ve [BoardChecks.cs](Assets/Editor/BoardChecks.cs) | İlk sahne açılışı ve editör içi mantık testleri. |

### Girdi, çarpışma ve ipucu

- `Press`, `Slide` ve `Turn` girdi zinciridir. `Board.Pick` en yakın aktif silecek doğru parçasını seçer. Merkez çizgisine seçim toleransı `17 + Rail = 22,5` birimdir.
- `ScraperDrag` her sürüklemede kazıyıcının mevcut açısından başlar. Ardışık işaretçi açılarının en kısa farkını `min(1, uzaklık / (0,85 × yarıçap))` ile çarparak hedef açıya ekler. Tam pivotta yön tanımsız olduğu için bir sonraki konum yeni referans olur.
- Engel varken hedef açı parmağı izler, kazıyıcı son geçerli açıda durur. Geri dönmek için parmakla temas açısını geri geçmek veya bırakıp yeniden tutmak gerekir. Bırakınca otomatik hizalama yapılmaz.
- Aynı anda tek sürükleme izlenir. `ScreenPointToLocalPointInRectangle` ile ekran konumu tahtaya çevrilir. Bir parmağın kimliği saklanır. Odak kaybı ve bırakma sürüklemeyi sonlandırır.
- `Hub = 8,5` ve `Rail = 5,5`. Hareketli uç, gövde ve sabit pivotlar için en yakın nokta ve mesafe testi uygulanır. Kenar kontrolünde uç, tahta sınırından en az `Rail` kadar içeride olmalıdır. Uç ve gövde çarpışmaları iki yönlü hesaplanır.
- Hareket yolunda yaklaşık 0,55 birimlik alt adımlar kullanılır. Engel bulununca son güvenli açı 16 ikili arama adımıyla belirlenir. Hızlı sürüklemede parçaların iç içe geçmemesi bu örneklemeye dayanır. `Hit` kodları `−3` serbest, `−2` çerçeve, `−1` zincir, sıfır ve üzeri diğer sileceğin dizi indeksidir.
- Zincirin fiziksel yolu iki pivot ve bir kontrol noktasından oluşan ikinci dereceden Bézier eğrisidir. 25 örnek, 4 birim yarıçapla test edilir. Zincire bağlı sileceğin kendi pivotu çevresinde küçük bir istisna vardır. Render edilen zincir ise ayrı bir PNG’dir. Geometri değişirse görseli de güncelle.
- `Carved` yalnızca taranan aralık büyüyünce tetiklenir. `Impact` temas sesine, `Finished` tamamlanma sesine bağlanır. Metal temas çiftleri, göreli hareket yaklaşık 1,2 birimi aşana kadar tekrar ses üretmez. Çerçeve ve zincir için ayrı 0,34 saniyelik tekrar eşiği vardır.
- `Hint` önce daha fazla ilerlemiş parçaları ve kısa tamamlanma yönünü dener. Doğrudan yol yoksa geçici olarak iki yönde 5°’lik en fazla 24 adım tarar. Başka bir parçayı serbest bırakan hamleyi önerir, deneme açılarını geri alır. Bu yerel arama her olası tahtayı çözen genel bir algoritma değildir.

### Arayüz ve çizim

- Hedef 60 FPS, renk uzayı Gamma, varsayılan masaüstü penceresi 450 × 860. Şirket `SCOOPS YAZILIM LIMITED SIRKETI`, ürün `Rotate Carve`, sürüm `1.0`. Oyundaki başlık **Sır Altı**, üst yazı **Kazıma Atölyesi · 360°**. UI Türkçe. Özel yayın kimliği ve mağaza ayarları henüz belirlenmedi.
- Canvas `ScreenSpaceOverlay`. Kamera culling maskesi 0. Oyun içeriği çalışma anında Canvas üzerinde oluşturulduğundan yalnızca kameranın varsayılan çıktısını almak boş görüntü verebilir. `EventSystem`, `StandaloneInputModule` ve `GraphicRaycaster` düğmeleri yönetir.
- İç kök 384 × 586. Güvenli alan ölçeği `min(genişlik / 392, yükseklik / 615)`. Tahta sol üst köşesi kök içinde `(32, 125)`. Ahşap çerçeve 384 × 384. Yerleşim değişirse `Local` dönüşümünü ve çerçeve hizasını birlikte kontrol et.
- Koyu petrol yeşili radyal zemin, ahşap çerçeve, krem yüzey ve turkuaz/sarı silecekler kullanılır. Başlık doku, diğer metinler Unity `LegacyRuntime.ttf` ile üretilir. HTML ve Unity arasında font, kenar yumuşatma ve efekt düzeyinde küçük farklar olabilir.

### Kazıma ve ses hissi

- `PaintMask` 800 × 800, `R8`, mipmapsiz, bir tahta birimi 2,5 piksel. Pürüzlü sınır konuma, bölüme ve silecek indeksine göre tekrarlanabilir biçimde hesaplanır. Geri dönüşte eski sınırlar rastgele titreşmez. Maske kirlendiğinde yeniden çizilip `SetPixelData` ve `Apply` ile yüklenir.
- Shader girişleri `_MainTex` boya, `_ArtTex` tablo, `_CutTex` maske, `_Crop` UV ölçeği ve konumu, `_Reveal` son açılma miktarı. Komşu maske örnekleri kırık dudak, derinlik ve gölgeyi oluşturur. Shader’daki `800` ile C# tarafındaki `PaintMask.Size` birlikte değişmeli.
- `Chips` 320 × 320 ayrı bir temiz alan dizisi ve en fazla 240 parça kullanır. Yeni temizlenen alan, kazıma ses şiddetini ve parçacık üretimini etkiler. Farklı sileceklerin örtüştüğü yerlerin yeniden parçacık üretmemesi bu diziye bağlıdır.
- Silecek yaklaşık 0,29 saniyede küçülür. Temas rengi ve kıvılcım yaklaşık 0,43 saniye sürer. Son turdan 0,32 saniye sonra kalan boya 0,68 saniyede kaybolur. 1. saniyede başlayan 0,62 saniyelik kadraj açılmasıyla eserin tamamı orijinal oranında gösterilir.
- `CarveSound` üç AudioSource ve 44,1 kHz çalışma anında oluşturulan AudioClip’ler kullanır. Kazımada filtrelenmiş gürültü, metalde kısa darbe ve farklı sürelerde sönen sekiz frekans, çerçeve ve zincirde daha tok bir ses vardır. Tur bitişinde iki ton, bölüm sonunda ek olarak dört notalık melodi çalar. Ses kapatma bölüm geçişinde korunur, oturumlar arasında kaydedilmez.

## 5. Sanat yönetimi ve kaynak dosyalar

Bütün çalışma zamanı görselleri [Assets/RotateCarve/Art](Assets/RotateCarve/Art/) içindedir. HTML’den görseller çıkarıldı ve çerçeve, logo, silecek atlası ile zincirler prototipin Canvas çizimlerinden aktarıldı. Desensiz boya, önceki aşamada üretilen `Eski-Boya.png` dokusudur. Harici görsel servisi kullanılmaz.

| Bölüm | Eser ve kaynak | Dosya | Kadraj odağı X / Y |
|---|---|---|---|
| 1 | Vincent van Gogh, [Yıldızlı Gece](https://commons.wikimedia.org/wiki/File:Van_Gogh_-_Starry_Night_-_Google_Art_Project.jpg), 1889 | `StarryNight.jpg` · 1280 × 1014 | 0,79 / 0,50 |
| 2 | Johannes Vermeer, [İnci Küpeli Kız](https://commons.wikimedia.org/wiki/File:Johannes_Vermeer_-_Girl_with_a_Pearl_Earring_-_670_-_Mauritshuis.jpg), yaklaşık 1665 | `Pearl.jpg` · 1280 × 1515 | 0,50 / 0,20 |
| 3 | Gustav Klimt, [Öpücük](https://commons.wikimedia.org/wiki/File:Klimt_-_The_Kiss.jpg), 1907–1908 | `Kiss.jpg` · 1280 × 1309 | 0,50 / 0,50 |

İlk bölümde gökyüzü kıvrımları, servi ve ay bulunan 1889 tablosu seçildi. İlk denemede kullanılan Rhône kıyısı manzarası elendi. Oynarken görsel, oranı bozulmadan kare alanı doldurur. Kazanınca eser adı, sanatçı ve tarih gösterilir.

| Varlık | Kullanım |
|---|---|
| `Paint.png` | 1254 × 1254 açık krem kabuklu boya. |
| `Frame.png`, `Logo.png` | 960 × 960 ahşap çerçeve ve 720 × 180 şeffaf başlık. |
| `Wipers.png` | 972 × 1260. Üç sütun × 14 satır. Hücre 324 × 90 piksel, ekranda 108 × 30 birim. Sütunlar normal, seçili, temas. Pivot `(14/108, 0,5)`. |
| `Chain10.png`, `Chain11.png` | Bölüm 2 normal ve temas zinciri. Her biri 960 × 960. |
| `Chain20.png`, `Chain21.png` | Bölüm 3 normal ve temas zinciri. Her biri 960 × 960. |

**Yeni bölüm eklerken en önemli bağımlılık** silecek ve zincir görsellerinin geometriye göre önceden çizilmiş olmasıdır. `Wipers.png` üstten alta 4 + 4 + 6 satır içerir. `Render` içindeki sıfır tabanlı satır `level * 4 + i`, mevcut üç düzende doğru sonuç verir. Yalnızca yarıçapı değiştirirsen görünür uç ve çarpışma sınırı ayrılabilir. `Board` sınıfı zinciri eğriyle hesaplar. Görsel zincirin pivotları ise PNG’ye işlenmiştir.

## 6. Git, kurulum ve test

Belge hazırlanırken `main` ve yereldeki `origin/main` aynı ilk commit’i gösteriyordu. Tam kimlik `d416167767cca74530e847388aaec5ad21b2e623`. Bu gözlem yerel Git kayıtlarından yapıldı. Belge eklenmeden önce çalışma ağacı temizdi. Git LFS 31 dosya izliyordu.

- `human-fortune` proje altyapısı için örnekti. `.gitattributes` aynı, `.gitignore` içinden yalnızca eski projeye özgü InterstitialFloorChain ve RacePets istisnaları kaldırıldı. Reklam, Firebase, analitik, mağaza, ödeme ve diğer oyun paketleri taşınmadı.
- `.asset` dosyaları ve görseller LFS kapsamındadır. `.unity`, `.prefab`, `.meta` gibi metin dosyalarında Unity Smart Merge tanımlıdır. Kaynak ve beraberindeki `.meta` dosyalarını birlikte taşı. `Library`, `Temp`, `Logs`, `UserSettings` ve derleme klasörleri üretilir, depoya eklenmez.
- LFS kancaları ve `merge.unityyamlmerge.driver` yerel Git ayarlarıdır. Yeni klona doğrudan geçmez. Bu Mac’te araç yolu `/Applications/Unity/Hub/Editor/6000.4.0f1/Unity.app/Contents/Helpers/UnityYAMLMerge`. Sürücü argümanları `merge -p --force %O %B %A %A`.
- Bu ortamda komutlar `rtk` üzerinden çalıştırıldı. Aşağıdaki örnekler makinedeki bu kurulumu kullanır. Başka bilgisayarda RTK yoksa doğrudan Git veya Unity çalıştırılabilir. Unity bağlantısı yalnızca Human Fortune’a bağlı görünüyorsa hedef projeyi doğrulamadan o bağlantıyla sahne değiştirme.

### Yeni klonda ilk kontrol

```sh
rtk git -C /Volumes/Resources/projects/rotate-carve status -sb
rtk git -C /Volumes/Resources/projects/rotate-carve lfs install --local
rtk git -C /Volumes/Resources/projects/rotate-carve lfs pull
rtk git -C /Volumes/Resources/projects/rotate-carve lfs ls-files
```

Unity’yi açmadan önce örneğin `Paint.png` gerçek bir görüntü olmalı. Birkaç satırlık Git LFS pointer’ı kaldıysa önce LFS indirmesini düzelt. Aynı sorun `ProjectSettings/*.asset` dosyalarını da etkileyebilir.

### Tekrarlanabilir test

Editörde **Rotate Carve → Check puzzles** seç. Proje başka bir Unity işleminde açık değilse komut satırından da çalıştırabilirsin.

```sh
rtk proxy /Applications/Unity/Hub/Editor/6000.4.0f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit -projectPath /Volumes/Resources/projects/rotate-carve -executeMethod BoardChecks.Run -logFile /private/tmp/rotate-carve-check.log
rtk rg 'ROTATE_CARVE|error CS|Exception' /private/tmp/rotate-carve-check.log
```

Beklenen çıktı `ROTATE_CARVE: Board checks passed` ve işlem çıkış kodu 0. Testler özel editör metodunda çalışır. `BoardChecks.Run` çarpışmayı, temas basılıyken tek olay üretimini, ayrılıp tekrar çarpmayı, geri taramayı, uç seçimlerini, zincir başlangıcını, ipucu çağrısının ilerlemeyi değiştirmemesini ve üç çözümü kontrol eder.

### Neler doğrulandı?

- Hedef proje klasörü Unity tarafından içe aktarıldı. Mantık testleri çalıştı. macOS oyuncusu derlendi. Ek bir geçici test çalışmasında gerçek oyun bileşenlerine `Press` ve `Slide` çağrıları gönderildi. Üç bölüm de `Won = true` sonucunu verdi.
- İpucu ve ses kapatma kontrol edildi. 40 × 5° hareket sonrasında 199° görünme hatası düzeltildi. Tekrarda 200° doğrulandı. Tam tur için üst sınır, bitiş öncesinde 359° kalır.
- Oyuncu görselleri açılışta, kısmi kazımada, zincirli bölümlerde ve finalde incelendi. Arka planda doğrudan ekran yakalama boş dönünce geçici kontrolde Canvas kamera moduna alındı ve RenderTexture kullanıldı. Teslim edilen oyun Overlay düzenindedir.
- Geçici `Preview.cs` ve `Generate.cs` projeye dahil edilmedi. Standart macOS derlemesi için Build Profiles üzerinden mevcut etkin sahneyle build al. Depoda kalıcı otomatik kayıt veya `-rcVerify` çalıştırıcısı yok.
- Önceki doğrulamanın yerel logları `/private/tmp/rc-final.log` ve `/private/tmp/rc-verify2.log` altındaydı. Bunlar geçici dosyalardır. Yeni makinede testleri yeniden çalıştır.

## 7. Bilinen sınırlar ve olası devam işleri

**Henüz doğrulanmayanlar.** Fiziksel iOS/Android cihaz, gerçek dokunma hissi, farklı çentik ve ekran oranları, mobil GPU performansı, uzun oturum, mobil ses gecikmesi ve mağaza dağıtımı. macOS testleri bunları garanti etmez. Unity portu HTML davranışını hedefler. Özel shader, yazı karakteri, parçacık ve sentezlenmiş sesler nedeniyle birebir piksel veya dalga biçimi eşitliği ölçülmedi.

**Mevcut kapsam.** Üç sabit bölüm bulunuyor. Kayıtlı ilerleme, kalıcı ses tercihi, enerji, hamle sınırı, sayaçlı kaybetme, ekonomi, reklam, analitik, çevrimiçi servis veya bölüm editörü uygulanmadı. Referans videodaki puan ve enerji göstergeleri tasarım kararı olarak alınmadı.

**Kullanıcı yeni bölüm isterse** aşağıdaki bağlantıları aynı değişiklikte ele almak gerekir.

1. `Board(int level)` içindeki konumlar, yarıçaplar, açılar ve zincir verisi. Yeni geometrinin başlangıçta kesişmediğini ve en az bir çözümü olduğunu kontrol et.
2. `RotateCarveGame` içindeki `Titles`, `Credits`, `Focus`, sahnedeki `paintings` dizisi ve yeni görselin `.meta` dosyası.
3. Üç bölüm düğmesi, `% 3` ile geçiş, son bölüm denetimi, altı elemanlı silecek havuzu ve 14 satırlı görsel eşlemesi. Özellikle dördüncü bölümün ilk satırı 14 olur. Mevcut `level * 4` formülü burada 12 üreteceği için satır başlangıçlarını ayrıca hesaplamak gerekir.
4. Zincir dizisi, görsel konumu, temas varyantı ve yeni atlas satırları. Daha çok bölüm planlanırsa veri odaklı bölüm tanımı ve çalışma anında çizilen zincirler değerlendirilebilir.
5. [BoardChecks.cs](Assets/Editor/BoardChecks.cs) içinde yeni çözüm rotası ve varsa hazırlık hamlesi. Sonra eski rotaları da çalıştır. Bir sonraki bölümde seçim, ipucu, ses, tekrar başlatma ve final kadrajını görsel olarak kontrol et.

**Performans iyileştirmesi istenirse** ilk ölçüm noktaları `PaintMask.Refresh` ve `Texture2D.Apply`, shader’ın komşu örnekleri, efekt mesh’i ve çalışma anında ses üretimidir. Mevcut maske değiştiğinde bütünüyle güncellenir. Profiler sonucu olmadan darboğaz varsayma.

## 8. Kaynak videolar ve deneme arşivi

Aşağıdaki dosyalar bu Mac’teki geliştirme geçmişine aittir. Unity projesini açmak için gerekli değiller.

| Dosya | Kullanıldığı karar |
|---|---|
| [İlk hareket videosu](</Users/yalcinhuddamoglu/Downloads/x_v_0fbcb369e74ef081a4da5ee58ad49d13.mp4>) ve [ikinci video](</Users/yalcinhuddamoglu/Downloads/x_v_46a3161699192fefa4038311d18b0faf.mp4>) | Sabit mesafe, çember üzerindeki hareket ve ilk top/delik hizalama fikri. |
| [Dönüş ve engelleme referansı](</Users/yalcinhuddamoglu/Downloads/x_v_922760a33f81e18457675bba2beed9b6.mp4>) | Var olan dönüş mantığını koruyarak kazıma ekleme isteği. |
| [iteration (2).mp4](</Users/yalcinhuddamoglu/Downloads/iteration (2).mp4>) | Eski katman, kazıyınca ortaya çıkan resim ve dökülen parçalar. Son tercihte dekoratif desen kaldırıldı. |

Yerel [görselleştirme klasöründe](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/>) eski fikirler, [Carousel](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/Carousel/Carousel.html>), [günlük nesne galerisi](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/Gundelik/Galeri.html>), [Hungry Beaks videosu](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/Hungry-Beaks.mp4>) ve ara prototipler bulunuyor.

**Dosya adı uyarısı.** Önceki denemelerde bazı HTML bağlantıları yeni sürüme yönlendirildi. Belge hazırlanırken `Cembersiz.html`, `Eski-Boya.html` ve `Kasatura.html` aynı çembersiz silecek dosyasını içeriyordu. Referansın SHA-1 değeri `5fb7775870c21d56c0bd27ed42a084a00f5e53e2`. `Sapsiz-Ustura.html` dosyasında kasatura, `Ustura.html` dosyasında sapsız ustura, `Sapli-Ustura.html` dosyasında saplı ustura bulunuyordu. Adların yerine içerikleri kontrol et. Güncel Unity aktarımı için [Cembersiz.html](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/Cembersiz.html>) ve [önizlemesi](</Users/yalcinhuddamoglu/.codex/visualizations/2026/12/15/01a27b16-99fd-73c2-8acd-f0fb1bc898fc/Cembersiz-Onizleme.jpg>) esas alınmalı.

---

Yeni oturuma bu dosyayla birlikte yapmak istediğin değişikliği yazman yeterli. Değişiklik sonrası güncel commit, değişen kurallar, test sonuçları ve yeni referansları bu dosyada güncel tutmak sonraki devri kolaylaştırır.
