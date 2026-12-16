# Sır Altı (Rotate Carve) — Bölüm tasarımı ve 1–100 yol haritası

**16 Aralık 2026 · Unity 6000.4.0f1 · Dikey telefon · Türkçe**

Bu dosya, seviye tasarımı konuşmalarının karar odaklı özetidir. Bir sonraki sohbetin önceki mesajlara, videolara veya plan dosyalarına ihtiyacı olmadan tasarım yapabilmesi için mevcut 30 bölümün sayısal verilerini ve sonraki 70 bölümün hedeflerini içerir. **1–30 oyunda var. 31–100 taslak.** Yeni bir talep gelmedikçe ilk 30 bölümü koru.

## 1. Yeni sohbete kopyalanacak görev

Aşağıdaki örnekte bölüm aralığını değiştirebilirsin. Sadece tasarım istiyorsan son paragrafı çıkar.

> Bu Markdown dosyasını Sır Altı oyunumun tasarım bağlamı olarak kullan. 31–35. bölümleri tasarla. İlk 30 bölümü koru. Önce bu aralığın oyuncuya ne öğreteceğini açıkla. Her bölüm için Türkçe ad, kısa oyun içi ipucu, mekanikler, her vidanın x/y konumu, sabit yarıçapı, başlangıç açısı, bıçak sayısı, varsa kısıtları ve çözüm sırasını ver. Hangi kolun hangi yolu kapattığını ve neden yer değiştirmesi gerektiğini anlat. Hazırlık hamlelerini derece ve yönle yaz. Birbirinin sadece aynası olan düzenler üretme.
>
> Dikey ekranda geniş alan kazınsın. Zorluğu doğru sırayı bulmaktan ve kazıyıcıları geçici olarak kenara almaktan üret. İlk öğretimde kuralı tek başına göster. Her bölümde başlangıçtan bitişe kadar geçerli en az bir rota ara. Ölçüm yapamadığın ve doğrulayamadığın sonuçları tahmin olarak işaretle. Proje dosyalarına erişimin yoksa sayısal tasarım ve test planı ver, Unity’de çalıştırmış gibi raporlama.
>
> Unity projesine erişimin varsa bu aralığı kampanyaya uygula ve testlerini ekle. 32 ve 35’te buzu zincirle, 34’te tek yönü zincirle birleştir. Mevcut 30 bölümü, 12 prototipi, kazıma hissini ve dokunma davranışını koru. Unity penceresini öne getirmeden çalış. Sonuçta değişen dosyaları, çözüm rotalarını, test durumunu ve varsa ekran görüntülerini paylaş.

**Örnek alternatif istekler**

- “36–39’u yalnızca planla. Her bölümün başlangıç ve son kazınmış alan görünümünü aynı ölçekte çiz.”
- “7. bölümdeki ilk hazırlık hamlesini daha anlaşılır yap. Vida sayısını ve uzun kolun açtığı alanı koru. Eski ve yeni çözümü kıyasla.”
- “Yeni mekanik eklemeden, sadece şu anki kampanya özellikleriyle 5 alternatif bölüm tasarla. Bunları 31–35 yol haritasından ayrı tut.”

## 2. Oyuncunun çözmesi gereken soru

**Hangi kazıyıcıyı nereye kadar çevirip bırakırsam diğerinin yolu açılır?** Oyuncu önce yüzeyi kazımaktan keyif almalı, sonra komşu kolların hareket alanlarını okumaya başlamalı. Bir kolu yarıda bırakmak doğru çözümün parçası olabilir. Sıkışıklığın nedeni görünür olmalı.

- **İlk dakikalar.** İlk iki bölümde hata yapma baskısı yok. Üçüncüde ilk belirgin temas, dördüncüde kısmi dönüş var. Sonraki seviyelerin hepsi serbest tam turlardan oluşursa oyun çok kısa ve kolay kalıyor.
- **Zorluk sırası.** Önce serbest kolu bul, sonra bir kola yer aç, daha sonra birkaç hazırlığı doğru sırala. Son aşamada tanıdık iki kuralı birleştir. Zor bir bölümün arkasına kısa, geniş kazımalı bir bölüm koy. Her seviyeyi bir öncekinden daha kalabalık yapmak gerekmiyor.
- **Ekranı kullan.** Üst, orta ve alt bölgelere anlamlı dönüş alanları yerleştir. Uzun kol geniş bir yüzey açsın, kısa kol dar bir geçidi yönetsin. Kazıyıcılar aynı yeri tekrar tekrar tarıyorsa merkezleri dağıt. Teması koruyarak boş köşeleri değerlendir.
- **Boylar esnek.** Kısa, orta, uzun, ekstra uzun tasarım dili olarak kullanılabilir. İlk taslaktaki 54 / 70 / 88 / 106 örnekti. Gerçek kampanyada 48–153 arasında ara değerler var. Her kolun boyu dönüş boyunca sabit. Ekrana sığdırmak için dönüş sırasında uzatma veya kısaltma yapma.
- **Okunabilirlik.** Uçlar birbirine karışmasın. İlk hamle için küçük ve anlaşılır bir ipucu yeterli. Sürekli ek panel, sayaç veya açıklamayla kazıma alanını daraltma. Bir kural öğretirken oyuncunun milimetrik parmak hareketi yapması gerekmesin.
- **Süre.** Ana plan süresiz. 33, 45 ve 60 için daha önce ayrı bir süre deneyi düşünülmüştü. Bu bir kampanya kuralı değil. Süre eklemek için ayrıca karar alınmalı.
- **Görsel bağlam.** Krem renkli kaplamanın altı şimdilik düz lacivert `#102449`. Çift taraflı metal kazıyıcının ucunda beyaz halkalı, içbükey, turkuaz tutamak var. Seçili kol altın sarısı olur. İnce boya ruloları kıvrılır ve aralıklı düşer. Yuvarlak uç görsel bir yönlendirmedir. Sapı yukarıda duran spatula son konuşmada çizilmiş bir konsept, mevcut modele veya kurallara uygulanmadı.

### Hangi eski kararı esas almalı?

| Konuşmadaki konu | Bugünkü karşılığı |
|---|---|
| İlk bölümde tek çok uzun, ikincide iki ayrı, üçüncüde iki temas eden kol | Bu ilk fikir daha sonra değişti. Güncel 2 / 3 / 4 düzenini ve kolaydan temasa geçişi koru. |
| Rotate Rings ile aynı adetler | 1–15 için aşağıdaki vida sayıları seçildi. Çok bıçaklı bir vida tek kazıyıcı sayılır. Yeni bölümlere aynı sayıları otomatik olarak dayatma. |
| Buzu 4. bölümde deneme | Bu, eski kare prototipin 4. tahtası. Dikey kampanyada ilk buz 8. bölümde. |
| İlk 100’de 7–8 mekanik | Plan sekiz özel kural içeriyor. İkili, üçlü ve dörtlü bıçaklar sonradan eklenen kazıyıcı biçimleri. Kilit halkası ve mıknatıs 100 sonrasına ayrıldı. |
| İlk 100 için eski kol adetleri | Eski plan daha seyrek ve kare tahta içindi. 31–100’de çözüm fikrini koru, sayıları ve boyları dikey oyun için yeniden belirle. |

**İlham kaynakları.** Sand Blocks konuşmalarından alınan fikir, kuralları aralıklarla öğretmek ve zor bölümler arasına rahat geçişler koymak. [Rotate Rings](https://apps.apple.com/us/app/rotate-rings/id6793924927) ve [incelenen oynanış videosu](https://www.youtube.com/watch?v=CimWzo0t7rc) için esas alınan noktalar yoğunluk, hareket sırası ve birbirini tutan parçalar. Aşağıdaki 1–100 akışı bizim oyunun planı. Kaynak oyunların resmi bölüm listesi olarak kullanma.

## 3. Oynanış ve sayısal kurallar

**Terimler.** Bir vida, etrafında dönen tek bir kazıyıcı grubunun merkezidir. Bir grupta 1–4 bıçak olabilir. Aşağıdaki “kol 3” ifadesi listenin üçüncü vidasını ve ona bağlı grubun tamamını anlatır. “Park etmek” bir grubu kısmen döndürüp bırakmak ve başka bir gruba geçmektir.

| Bıçak | Yerleşim | Grubu tamamlamak için yeni açı |
|---:|---|---:|
| 1 | Tek uç | 360° |
| 2 | Zıt iki uç | 180° |
| 3 | Eşit aralıklı Y | 120° |
| 4 | Eşit aralıklı artı | 90° |

- Herhangi bir bıçaktan sürükleyince hepsi aynı açı kadar döner. Tek bir bıçağın engellenmesi bütün grubu durdurur. Grup bitince bütün bıçaklar birlikte kalkar. Sonunda tek disk açılır. Fazladan bıçak aynı yarıçapta kazınan toplam alanı katlamaz.
- Aynı yayı ileri geri taramak ek ilerleme sağlamaz. Açılar 360° geçişinde sıfırlanmadan izlenir. İlerleme, ulaşılan en yüksek ve en düşük açı farkının hedef açıya oranıdır. Örneğin başlangıçtan +80°, sonra −30° dönüşte ilerleme hâlâ 80°’dir. Başlangıcın 20° gerisine gidilirse 100° olur.
- Tamamlanan grup engel olmaktan çıkar. Bütün gruplar tamamlandığında bölüm kazanılır. **Kazınan piksel yüzdesi ayrı bir görsel kalite ölçüsüdür.** Bir seviyeyi kazanmak için ekranın her pikseline erişmek gerekmez.
- Buzlu grup başlangıçta hareket etmez ve yolu kapatır. Her tamamlanan vida grubu sayacı bir azaltır. Kısmi dönüşler ve bir grubun birden fazla bıçağı fazladan sayılmaz. Sayaç sıfıra indiğinde buz kırılır. Buzlu çoklu grupta tüm uçlar kilitlidir.
- Uç en belirgin tutma yeridir. Gövdeden seçim de mümkündür. Vida yakınında ince ayar, uçta hızlı dönüş vardır. Görsel tutamak eklenince bu kontrol değişmedi.

### Buzun çözümü değiştirmesi

- 8’de 1 ile öğret. 9, 12 ve 20’de 3, 10, 13 ve 22’de 2, 15 ve 23’te 4 kullanılıyor. Yeni bölümde sayıyı sabit 1 bırakma. `.ThawAfter(n)` değerini yerleşime göre seç.
- Önce buzlu kolu oynatmadan n grubun tamamlanabildiğini göster. Sonra açılan kolun neyi mümkün kıldığını anlat. Örneğin 15’te merkezdeki dörtlü kilitli. Üstte iki, altta iki grup tamamlandıktan sonra merkez 90° dönerek komşulara yer bırakıyor. 23’te önce dört grubu bitirip ardından serbest kalan tek yönlü oku kullanıyorsun.
- Kullanılabilir buzlu grup sayısı şu an bir. Aynı seviyede birden fazla buzlu grup veya farklı çözülme koşulları istenirse veri modelini genişlet. Gelecek bölüm taslaklarındaki “ilk tur” ifadelerini gerektiğinde bu kurala göre yeniden değerlendir.

### Yerleşim hesabı

1. Tahta **320 × 720** tasarım birimi. Sol üst (0,0), sağa X, aşağı Y artar. `(x, y, r, açı)` sırasıyla vida merkezi, yarıçap ve ilk bıçağın başlangıç açısıdır. 0° sağ, +90° aşağı, ±180° sol, −90° yukarı. Pozitif dönüş saat yönünde. Veride derece, çalışma anında radyan kullanılır.
2. Bıçak `k` için açı `a + k × 360° / n`, uç `(x + r cos(aₖ), y + r sin(aₖ))`. Sabit vidalı kolda `r + 5,5 ≤ min(x, 320 − x, y, 720 − y)` olmalı. Bu sadece çerçeve koşuludur.
3. Kol yarı genişliği 5,5, vida yarıçapı 8,5 birim. Buzlu engel için ek pay 3. İki düz kol arasındaki 11 ve kol–vida arasındaki 14 birim temas için ilk kontroldür. Başlangıçta gövdelerin kesişmediğini, her uçtan seçim yapılabildiğini ve dönüş boyunca diğer vidaların yolu nasıl etkilediğini ayrıca kontrol et.
4. Farklı grupların başlangıç uçları arasında **36 birimden fazla** mesafe mevcut test koşulu. Görsel yuvarlak tutamağın merkezi mantıksal uçtan 4 birim içeride. Yoğun yerleşimde ikisini de dene. Bağımsız iki grubun tam dönüş alanları için merkez mesafesi `r₁ + r₂ + 11` değerinden büyükse çemberler ayrıdır. Örtüşme tek başına zorunlu bir engel oluşturmaz, başlangıç açılarını dene.
5. Kampanyada aynı veriden her yüklemede yeni grup nesneleri üretilir. Bir grubun boyunu değiştirmek için yerleşimdeki yarıçapı düzenle. Görsel model ölçeğini, dokunma toleransını veya çarpışma kalınlığını kullanma.

## 4. Mevcut kampanya · Bölüm 1–30

Aşağıdaki veriler `Campaign.cs` ve `BoardChecks.CheckCampaign()` üzerinden alındı. **Vida** bağımsız grup sayısıdır. **Serbest** başlangıçta izin verilen yönde (çift yönlüde saat yönünde) tek sürüklemede tamamlanabilen grup sayısıdır. **Park** örnek çözümdeki kısmi hareket sayısıdır, matematiksel minimum değildir. **Buz #3 (2)** üçüncü grubun iki başka grup tamamlanana kadar donmuş olduğunu, **#3 × 4** üçüncü vidanın dört bıçağı olduğunu gösterir. Ok +1, birinci grubun saat yönünde, Ok -2 ikinci grubun ters yönde döndüğünü belirtir.

| No | Bölüm | Vida | Serbest | Park | Özellik | Oyuncuya verilen ipucu |
|---:|---|---:|---:|---:|---|---|
| 1 | İki büyük daire | 2 | 2 | 0 | — | İki kazıyıcıyı da birer tur döndür. |
| 2 | Küçük ada | 3 | 3 | 0 | — | İstediğin koldan başla. |
| 3 | İlk temas | 4 | 2 | 0 | — | Ortaya yer açmak için dıştaki kolları döndür. |
| 4 | Yarım bırak | 7 | 2 | 1 | — | Bir kolu biraz çevirip bırak. |
| 5 | İkili kazıyıcı | 7 | 2 | 1 | #5 × 2 | İki uç birlikte döner. Yarım tur yeter. |
| 6 | Beşli döngü | 9 | 1 | 2 | — | Üstteki beş koldan birini yana çek. |
| 7 | Önce yer aç | 7 | 0 | 2 | — | Bir kolu yana çekip komşusuna yer aç. |
| 8 | Buz ve üç kol | 9 | 1 | 2 | Buz #1 (1), #5 × 3 | Buzu kır. Üçlü kazıyıcı 120° döner. |
| 9 | Dört düğüm | 12 | 2 | 4 | Buz #6 (3) | Üç kolu bitir, sonra buzu aş. |
| 10 | Dörtlü kazıyıcı | 6 | 0 | 4 | Buz #3 (2), #3 × 4 | Altta iki kol bitir. Dörtlüye 90° yeter. |
| 11 | Karşı akış | 6 | 1 | 2 | #3 × 2 | İkili kolu yana çek, üst geçidi aç. |
| 12 | Dar köşe | 9 | 1 | 3 | Buz #5 (3) | Üç kol bitir. Buzlu köşeyi aç. |
| 13 | Çifte çıkış | 7 | 2 | 1 | Buz #3 (2) · #3 × 3 | İki kolu bitir, üçlü kolu çöz. |
| 14 | Çapraz geçiş | 14 | 1 | 6 | — | Sağ alttan başla. Çiftleri sırayla ayır. |
| 15 | Buzlu merkez | 9 | 0 | 5 | Buz #5 (4) · #5 × 4 | Dört kol bitir. Merkezdeki buzu kır. |
| 16 | Okun izi | 2 | 2 | 0 | Ok +1, -2 | Üstte saat yönünde, altta tersine çevir. |
| 17 | Arkadaki kol | 5 | 2 | 1 | Ok -3 | Ortadaki okun yolunu iki uçtan aç. |
| 18 | Tek geçit | 8 | 1 | 3 | Ok +1, -7 | Oklu kola yer açmak için komşusunu çek. |
| 19 | Ters akıntı | 4 | 1 | 1 | Ok +1, -4 | Büyük kollar zıt yönde döner. |
| 20 | Buzlu dönüş | 9 | 0 | 3 | Buz #5 (3) · Ok +1, -8 | Üç kol bitir. Okların yönüne dikkat et. |
| 21 | Serbest tur | 4 | 3 | 0 | #4 × 2 | En geniş yaydan başlayabilirsin. |
| 22 | Önce dış halka | 7 | 2 | 1 | Buz #4 (2) · #5 × 2 · Ok -1 | İki kolu bitir. İkiliye yer aç. |
| 23 | Merkezden kenara | 9 | 0 | 4 | Buz #5 (4) · Ok +5 | Dört kol bitir. Buzdaki oku serbest bırak. |
| 24 | İki çift | 8 | 1 | 3 | Ok -4, +7 | Oklu kolları yarıda bırakıp geçit aç. |
| 25 | Üç ok | 11 | 1 | 4 | Ok +1, -6, +9 | Üç okun yolunu sırayla aç. |
| 26 | İlk zincir | 2 | 1 | 0 | Zincir 1–2 | Üst kolu tamamla. Zincir kopacak. |
| 27 | Biraz yaklaş | 5 | 2 | 2 | Zincir 1–2 | Sağ üstteki zincirli ucu sola yaklaştır. |
| 28 | Kısa mesafe | 8 | 1 | 3 | Zincir 3–4 | Zincirli ucu merkeze yaklaştırıp bırak. |
| 29 | Yol kenarı | 5 | 1 | 2 | Zincir 2–3 | Üst yayı aç. Zincirin sağ ucunu içeri al. |
| 30 | Dar yay | 10 | 0 | 4 | Zincir 5–6 | Üstte iki geçit açıp zinciri gevşet. |

**Zorluk nasıl okunur?** 7’de hemen tamamlanabilen kol yok, buna rağmen 3. kolu 80° çevirmek ilk grubun yolunu açıyor. 9’da 12 vida ve dört hazırlık hareketi var. 10’da yalnızca altı vida var ama ilk tamamlanma iki hazırlık gerektiriyor. 13’te oyuncu iki başlangıçtan birini seçebilir. 14’te altı ayrı park hamlesi yoğunluğu artırıyor. Yeni bölüm tasarlarken vida sayısının yanına bu farkları da yaz.

### Örnek çözüm rotaları

Numaralar 1’den başlar ve Ek A’daki sıra ile eşleşir. Tek sayı o grubu saat yönünde tamamla, eksi işareti ters yönde tamamla demektir. `P3(−45°)` üçüncü grubu **o andaki konumundan** 45° ters yönde çevirip bırak demektir. Park ettiğin grubu daha sonra tamamlamalısın. Çoklu grupta “tamamla” kendi hedef açısına ulaşmak demektir.

| Bölüm | Testte kullanılan sıra |
|---:|---|
| 1 | 1 → 2 veya -2 → -1 |
| 2 | 1 → 2 → 3 veya -3 → -2 → -1 |
| 3 | 1 → 4 → 3 → 2 |
| 4 | 6 → 7 → 5 → 4 → P2(+65°) → 1 → 3 → 2 |
| 5 | 7 → 5 → 3 → 4 → 6 → P2(+55°) → 1 → 2 |
| 6 | 7 → 9 → P3(-90°) → 1 → 2 → 4 → 5 → 3 → P8(-55°) → 6 → 8 |
| 7 | P3(+80°) → 1 → 2 → 4 → 5 → 3 → P7(+55°) → 6 → 7 |
| 8 | 8 → 1 → 2 → 4 → P5(-45°) → 6 → 5 → 3 → P9(+55°) → 7 → 9 |
| 9 | 2 → 4 → 5 → 7 → P3(+35°) → 1 → 3 → P8(+35°) → 6 → 8 → P11(+45°) → 9 → 11 → P12(-60°) → 10 → 12 |
| 10 | P4(-65°) → P5(-90°) → 6 → 4 → P3(+45°) → 1 → 5 → P3(-45°) → 2 → 3 |
| 11 | 1 → P3(-40°) → 2 → 3 → P5(-50°) → 4 → 6 → 5 |
| 12 | 3 → P2(-40°) → 1 → 2 → 5 → 4 → P8(+40°) → 6 → 8 → P9(-40°) → 7 → 9 |
| 13 | 2 → 6 → 7 → 5 → P3(-40°) → 1 → 3 → 4 |
| 14 | 14 → P4(-40°) → 1 → P3(-40°) → 2 → 3 → P5(+45°) → 4 → 6 → 9 → 7 → P8(+40°) → 5 → P11(+45°) → 10 → 8 → 11 → P13(-40°) → 12 → 13 |
| 15 | P3(-40°) → 1 → P4(+40°) → 2 → P6(+60°) → P9(-55°) → 8 → P7(-65°) → 9 → 5 → 6 → 7 → 3 → 4 |
| 16 | 1 → -2 |
| 17 | 4 → 5 → P1(-70°) → 2 → -3 → 1 |
| 18 | 3 → 4 → P2(-60°) → 1 → 2 → P8(+40°) → 6 → 8 → P5(-40°) → -7 → 5 |
| 19 | 1 → 2 → P3(+65°) → -4 → 3 |
| 20 | P2(+45°) → 1 → P8(-40°) → 6 → -8 → 5 → 3 → 4 → 2 → P9(-40°) → 7 → 9 |
| 21 | 2 → 3 → 1 → 4 |
| 22 | -1 → 6 → 2 → 4 → P5(+40°) → 3 → 5 → 7 |
| 23 | P3(+50°) → 1 → P6(+55°) → 8 → P4(-40°) → 2 → 4 → 5 → 6 → 3 → P9(-40°) → 7 → 9 |
| 24 | 1 → 2 → P4(-40°) → 3 → -4 → P8(+40°) → 6 → 8 → P7(+40°) → 5 → 7 |
| 25 | 9 → P3(-40°) → 1 → 2 → 4 → 3 → P7(-40°) → 5 → 7 → P8(-40°) → -6 → 8 → P11(+40°) → 10 → 11 |
| 26 | 1 → 2 |
| 27 | 4 → 5 → P2(+25°) → 1 → P3(+40°) → 2 → 3 |
| 28 | 1 → P4(-20°) → 3 → 2 → 4 → P5(-40°) → 6 → 5 → P8(-40°) → 7 → 8 |
| 29 | 1 → P3(+20°) → 2 → 3 → P5(-50°) → 4 → 5 |
| 30 | P4(+65°) → 2 → P3(-60°) → 1 → 3 → P6(-20°) → 5 → 6 → 4 → P8(+50°) → 7 → 9 → 10 → 8 |

### Ekranda elle açılan alan

Önceki Unity önizlemesinde ilk 10 bölüm, yuvarlak tutamağın merkezinden sürüklenerek üç dikey ekranda tamamlandı. Aşağıdaki yüzdeler son otomatik açılma öncesi boya maskesinden, tüm ekran alanına göre hesaplandı. Güvenli alanın altından 28, üstünden 44 piksel çıkarılmıştı. Bunlar karşılaştırma verisidir, geçme barajı veya fiziksel cihaz testi değildir.

| Ekran | B1 | B2 | B3 | B4 | B5 | B6 | B7 | B8 | B9 | B10 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 396 × 704 | 54,0 | 51,1 | 55,4 | 62,4 | 62,4 | 62,1 | 61,2 | 61,7 | 60,5 | 58,5 |
| 396 × 858 | 69,1 | 65,3 | 69,7 | 79,8 | 79,8 | 79,4 | 78,3 | 79,0 | 77,4 | 72,0 |
| 396 × 880 | 67,4 | 63,9 | 67,9 | 78,1 | 78,0 | 77,6 | 76,6 | 77,2 | 79,9 | 70,2 |

11–30 aynı güvenli alanlarla Unity’de tutamak merkezlerinden sürüklenerek denendi. Değerler ekran yüzdesidir.

| Bölüm | 396 × 704 | 396 × 858 | 396 × 880 |
|---:|---:|---:|---:|
| 11 | 59,04 | 75,51 | 73,62 |
| 12 | 61,69 | 78,93 | 76,96 |
| 13 | 60,84 | 77,81 | 75,87 |
| 14 | 63,02 | 80,55 | 78,54 |
| 15 | 61,71 | 78,93 | 76,95 |
| 16 | 54,40 | 69,09 | 67,36 |
| 17 | 60,09 | 76,86 | 74,94 |
| 18 | 62,41 | 79,82 | 77,83 |
| 19 | 57,27 | 73,23 | 71,40 |
| 20 | 62,81 | 80,31 | 78,30 |
| 21 | 59,33 | 75,87 | 73,98 |
| 22 | 62,51 | 79,93 | 77,93 |
| 23 | 61,98 | 79,22 | 77,24 |
| 24 | 62,37 | 79,76 | 77,76 |
| 25 | 63,95 | 80,23 | 78,22 |
| 26 | 54,24 | 68,62 | 66,90 |
| 27 | 57,75 | 73,84 | 71,99 |
| 28 | 62,00 | 79,29 | 77,31 |
| 29 | 59,20 | 75,76 | 73,87 |
| 30 | 63,55 | 81,26 | 79,22 |

**Yeni tasarımlar için öneri.** 396 × 858’de geniş kazıma hedefleyen bölümlerde önce 11–30’un yaklaşık %69–82 aralığıyla kıyasla. Diğer ekran oranlarını kendi sütunlarıyla karşılaştır. `FitScreen` tüm kampanyada dikeyde toplam 10 birim pay ayırıyor. Alan azsa boşlukları, yarıçapları ve tekrarlanan bölgeleri incele.

## 5. Mekaniklerin durumu

Kampanyada temel dönüş, çok bıçaklı gruplar, buz, tek yön ve tek zincir çalışıyor. Aşağıdaki takvim eski 100 bölüm taslağından gelir. **Prototip** ifadesi, davranışın ayrı bir test tahtasında mevcut olduğunu gösterir. Yeni bir kampanya satırı eklemek o davranışı otomatik etkinleştirmez.

| İlk bölüm | Mekanik | Durum ve tasarım kuralı |
|---:|---|---|
| 8 | Buz | Kampanyada var. 8’de sayaç 1. Sonraki bölümlerde 2–4 grup tamamlanması gerekir. Buzlu kolun açılması gerçek bir geçidi serbest bıraksın. |
| 16 | Tek yön | Kampanyada var. Ok yalnızca yönü kısıtlı kollarda görünür. Ters hareket engellenir. Oyuncunun hata yapınca geri alınamaz konuma düşmediğini sınamak önemli. |
| 26 | Zincir | Kampanyada var. İki hareketli bağlantı arasındaki düz mesafe zincir boyunu aşamaz. Diğer ucu yaklaştırarak boşluk kazanılır. Bağlı bir grup tamamlanınca ilgili zincir kopar. |
| 40 | Görünür anahtar | Prototip. Anahtar en baştan görünür. Gövde veya uç temas edince kilide uçar, uçuş tamamlanınca kilitli grup açılır. |
| 50 | Dişliler | Prototip. Küçük dişlilerle bağlı iki vida ters yönlerde birlikte döner. İki taraftan birinin engellenmesi ikisini durdurur. Tek vidalı çoklu bıçaktan farklıdır. |
| 65 | Düğme ve bariyer | Prototip. Kolun ucu düğmede kaldığı sürece bariyer iner. Parmağı kaldırmak serbest. Uç ayrılınca bariyer geri yükselir, aradaki kolu ezmez. |
| 80 | Raylı vida | Prototip. Vidayı sürüklemek ekseni kaydırır, kolu tutmak döndürür. Kazınmış iz eski konumunda kalır. |
| 92 | Çoklu zincir | Prototip. Merkez iki ayrı mesafe sınırına bağlı. İki bağlantıyı da ayarla. Merkezi tamamlamak iki zinciri birlikte bırakabilir. |
| 100 sonrası | Kilit halkası | Prototip. Halka açıklığını ve kolu sırayla ilerleterek geçit açılır. |
| 100 sonrası | Mıknatıslı uçlar | Prototip. İki renkli ucu buluşturmak sürgüyü geri çeker ve başka bir kolun yolunu açar. |

**Boyun kararı değiştirdiği üç örnek.** Mevcut prototip eşikleri korunursa 40’ta anahtar vidadan 103 birim uzakta olabilir. Temas payı 12 olduğu için 88’lik kol erişemez, 106’lık kol doğru açıyla erişir. 66’da 106 birim uzaktaki düğme için uç mesafesi 15’ten küçük olmalı. 88’lik kol 18 birim kısa kalır. 85’te ray üzerinde ekseni kaydırmak anahtar mesafesini 126’dan 106’ya indirebilir. Bu sayılar birer tasarım örneğidir, geçerli bir yerleşim ve çözüm ayrıca gerekir.

## 6. Taslak kampanya · Bölüm 31–100

Adlar, zorluklar ve çözüm fikirleri önceki 100 bölüm planından aktarıldı. Bunlar tasarım hedefleri. Henüz doğrulanmış koordinat veya test rotası yok. Adet ve boyları yoğun dikey düzene göre belirle. İkili, üçlü ve dörtlü grupları gerektiğinde kullan. Ek gruplara alan açma veya anlamlı bir hareket sırası oluşturma görevi ver.

### 31–39 · Zincir ve hareket mesafesi

| No | Taslak adı | Zorluk | Kural | Hedeflenen karar veya çözüm |
|---:|---|---|---|---|
| 31 | Buz molası | Normal | Buz | Uzun kolun serbest turuyla buzu çöz. İki kolay dönüşle resmi aç. |
| 32 | Buzlu bağlantı | Normal | Buz + Zincir | Zincirin bir ucu donmuş. Bağımsız kolu tamamlayıp buzu kır, sonra bağlantıyı gevşet. |
| 33 | Ters taraftan | Zor | Zincir | Zincir gerildiğinde aynı kolda ısrar etmek yerine diğer bağlantıdan boşluk kazan. |
| 34 | Dıştaki ok | Normal | Zincir + Tek yön | Bağlı olmayan yönlü kolu çıkar. Zincir çiftine iki yönde de manevra alanı ver. |
| 35 | Biriken boşluk | Çok zor | Buz + Zincir | Merkezde zincir, kenarda buz. Zincirli bir kolun ilk tam turu iki engeli birlikte kaldırsın. |
| 36 | Büyük kazıyıcı | Normal | Temel | İki küçük kolu tamamla. Ekstra uzun kolun turunda tablo tek geniş yayla açılsın. |
| 37 | Ters bağlantı | Normal | Zincir | Kısa zincir bağlantısı sağda olsun. Taraf değiştiren düzende önce gevşekliği bul. |
| 38 | Yan kapı | Normal | Zincir + Tek yön | Yan kolu ok yönünde bitir. Artık kullanılabilir boşlukta zinciri hafifçe gevşet. |
| 39 | Son halka | Zor | Buz + Zincir | Donmuş kol zincirin erişim yolunda. Uzak köşede ilk turu açmak için iki kolu sırala. |

### 40–49 · Anahtar ve erişim sırası

| No | Taslak adı | Zorluk | Kural | Hedeflenen karar veya çözüm |
|---:|---|---|---|---|
| 40 | Altın anahtar | Normal | Anahtar | Ekstra uzun kolun ilk dönüşünde uzaktaki görünür anahtara dokun. Anahtar kilide uçsun ve kısa kolu açsın. |
| 41 | Yarı yolda | Normal | Anahtar | Anahtarı tam turdan önce al. Açılan kolu döndürüp ilk kolun kalan yayına yer aç. |
| 42 | Uca gerek yok | Normal | Anahtar | Anahtarı kazıyıcının orta kısmının süpürdüğü yola koy. Temas için ucu hedeflemek gerekmesin. |
| 43 | Tek yönde teslim | Zor | Anahtar + Tek yön | Anahtarı taşıyan yayın önünde bir kol var. Önce yolu aç, sonra ok yönünde anahtara ulaş. |
| 44 | Çöz ve aç | Normal | Anahtar + Buz | Önce bağımsız kolu tamamla. Çözülen kolla anahtarı alarak farklı bir kilidi aç. |
| 45 | Kilitli uç | Çok zor | Anahtar + Zincir | Zincirin uzak ucu kilitli. Önce anahtarı al, sonra o ucu yaklaştır ve zinciri kopar. |
| 46 | Kısa kestirme | Normal | Anahtar | Görünür anahtar başlangıç ucuna yakın. Kilidi hızlı açıp geniş bir tur yap. |
| 47 | Zincir ve ok | Normal | Zincir + Tek yön | Zincirli kolu biraz içeri al. Tek yönlü dış kolu geçirip çifti çöz. |
| 48 | İçten dışa | Zor | Anahtar + Buz | Anahtar dıştaki kilidi açar. İlk tam tur donmuş merkezi serbest bırakır. |
| 49 | İki aşamalı geçit | Çok zor | Anahtar + Zincir | Yan kolu park edip anahtara ulaş. Serbest kalan bağlantıyı yaklaştır ve merkezdeki zinciri kopar. |

### 50–64 · Dişliler ve bağlı hareket

| No | Taslak adı | Zorluk | Kural | Hedeflenen karar veya çözüm |
|---:|---|---|---|---|
| 50 | Aynalı dönüş | Normal | Dişliler | İki kola bağlı dişlilerin birini döndür. Her iki kol ters yönde kazır ve birlikte tamamlanır. |
| 51 | Öbür tarafa bak | Normal | Dişliler | Seçilen kol serbest. Eşinin önündeki kısa kolu kaldırınca dişliler tekrar döner. |
| 52 | İki uçta engel | Normal | Dişliler | Dişli çiftinin iki yanında birer kol var. İkisini de geniş alana çek. |
| 53 | Geçici aralık | Zor | Dişliler | Dişlileri kısmen çevir. Boşalan köşeden engeli çıkarıp çifte geri dön. |
| 54 | Buzlu dişli | Normal | Buz + Dişliler | Bağlı çiftin biri donmuşken ikisi de bekler. Serbest üçüncü kol buzu kırsın. |
| 55 | Senkron | Çok zor | Dişliler | Önce dişlilerle bir boşluk aç, sağdaki kolu temizle, tersine çevirip soldaki kolu kurtar. |
| 56 | Işıltılı mola | Normal | Anahtar | Tek temasta kilit açılır. Kalan iki alan bağımsız tamamlanır. |
| 57 | Eş kolun anahtarı | Normal | Anahtar + Dişliler | Dişlinin diğer kolu anahtarı süpürür. Kilidi açılan dış kolu çıkar. |
| 58 | Dar geçiş | Zor | Dişliler + Tek yön | Dişli çiftini açık konumda bırak. Tek yönlü dış kolu geçir, sonra çifti tamamla. |
| 59 | Çifte başlangıç | Normal | Dişliler | Bağımsız iki kısa kol ve bir dişli çifti var. İki farklı başlangıç sırasını kabul et. |
| 60 | Dişli kilidi | Çok zor | Anahtar + Dişliler | Kısmi çift dönüşle anahtarı al. Açılan kol iki çarkın geçişini sırayla serbest bıraksın. |
| 61 | Hatırlatma | Normal | Zincir | Zincirli uca yer açmak için kısa kolu tamamla. Diğer ucun turuyla zinciri kopar. |
| 62 | Ayrı çiftler | Normal | Zincir + Dişliler | Bir zincir çifti ve bir dişli çifti. Önce iki grubun hareketini ayrı ayrı göster. |
| 63 | Ortak koridor | Normal | Zincir + Dişliler | Dişli çiftini tek hamlede tamamla. Boşalan koridoru kullanarak zincirli ucu merkeze yaklaştır. |
| 64 | Donmuş geçit | Zor | Buz + Dişliler | Dişliler donmuş yan kola dayanmadan önce yer açsın. Serbest kolu tamamla, buzu çöz ve dişlilere dön. |

### 65–79 · Düğme ve bariyer

| No | Taslak adı | Zorluk | Kural | Hedeflenen karar veya çözüm |
|---:|---|---|---|---|
| 65 | Düğmede kal | Normal | Düğme ve bariyer | Sol kolu altın düğmenin üzerinde bırak. Bariyer inince sağdaki kolu tamamla. |
| 66 | Elini kaldır | Normal | Düğme ve bariyer | Ekstra uzun kolu uzaktaki düğmede bırak. Parmağın kalkınca bariyer açık kalsın. Diğer kolu geçir. |
| 67 | Tekrar aç | Normal | Düğme ve bariyer | Düğmeden uzaklaşınca bariyer yükselir. Aynı düğmeye geri dönecek kadar alan bırak. |
| 68 | Park sırası | Zor | Düğme ve bariyer | Küçük bir engel düğme yolunda. Onu park et, düğmeye bas ve diğer kolu geçir. |
| 69 | Buzlu düğme | Normal | Buz + Düğme ve bariyer | İlk tur düğmeye erişen kolu çözer. Düğmeyi basılı tutarak geçidi aç. |
| 70 | Tek geçiş | Çok zor | Düğme ve bariyer + Tek yön | Ok yönünde giden kolu bariyere getirmeden önce düğmeyi basılı bırak. Yan kolun yerini iyi seç. |
| 71 | Çifte ödül | Normal | Dişliler | Dişli çiftini tek sürüklemeyle bitir. Kalan kol tablonun merkezini açsın. |
| 72 | Kapalı kumanda | Normal | Anahtar + Düğme ve bariyer | Düğme kolu kilitli. Anahtarı alarak önce onu aç, sonra bariyeri indir. |
| 73 | Bariyerin ardı | Zor | Anahtar + Düğme ve bariyer | En uzun kolla düğmeyi basılı tut. Diğer kolla bariyerin arkasındaki anahtara dokun ve kilidi aç. |
| 74 | İki rota | Normal | Düğme ve bariyer | Düğmeye iki taraftan ulaşılabilir. Dıştaki iki kol için sıra serbest kalsın. |
| 75 | Zincirli geçiş | Çok zor | Zincir + Düğme ve bariyer | Düğmeyi bağımsız bir kolla tut. Bariyer inince zincirli ucu içeri al ve serbest kalan kolu tamamla. |
| 76 | Hızlı açılış | Normal | Buz | Geniş dış yayı tamamla. Ortadaki buz kırılınca iki turla tabloyu bitir. |
| 77 | Çift kumanda | Normal | Dişliler + Düğme ve bariyer | Düğmeye bağımsız kolla bas. Açılan geçitten dişli çiftinin bir ucunu geçir. |
| 78 | Park ve çevir | Normal | Dişliler + Düğme ve bariyer | En uzun kolla düğmeye ulaş. Dişli çiftini geçirdikten sonra diğer kolları bitir. |
| 79 | İki kilit türü | Zor | Anahtar + Düğme ve bariyer | Anahtar düğme kolunu açar. Düğmenin yerini koruyarak geçidi boşalt ve içteki kolları kurtar. |

### 80–91 · Raylı vida

| No | Taslak adı | Zorluk | Kural | Hedeflenen karar veya çözüm |
|---:|---|---|---|---|
| 80 | Vidayı kaydır | Normal | Raylı vida | Önce vidayı rayda kaydırarak sabit engelden uzaklaş. Sonra kolu ucundan döndür. |
| 81 | İki tutuş | Normal | Raylı vida | Uzun kolun ucundan biraz çevir, vida başını kaydır ve tam tura devam et. |
| 82 | Eski iz | Normal | Raylı vida | Bir parçayı kazı, ekseni kaydır ve yeni merkezden devam et. Eski iz yerinde kalsın. |
| 83 | Rayın ortası | Zor | Raylı vida | İki uçta da dönüşü engelleyen kollar var. Önce ortada geniş bir güvenli aralık bul. |
| 84 | Rayda buz | Normal | Buz + Raylı vida | Bağımsız turla donmuş raylı kolu çöz. Vidayı serbest tarafa kaydır. |
| 85 | Erişim mesafesi | Çok zor | Anahtar + Raylı vida | En uzun kolun bile ilk konumundan ulaşamadığı anahtara raylı vidayı kaydırarak eriş. Açılan kolu bitirip ekseni tam tur için geri çek. |
| 86 | Hızlı teslim | Normal | Anahtar | Anahtarı ilk çeyrek turda al ve iki basit turla merkeze dön. |
| 87 | Karşı uç | Normal | Raylı vida | Ray bu kez diğer yönde boşluk açar. Başlangıç konumunu okuyup doğru uca git. |
| 88 | Ray ve çarklar | Zor | Dişliler + Raylı vida | Raylı kolu iki çarkın ortak alanından çıkar. Dişliler kalkınca raylı kolu tamamla. |
| 89 | Kısa yol | Normal | Anahtar + Raylı vida | Anahtarlı çift ve raylı kol ayrı bölgelerde. Önce hangisini istersen çöz. |
| 90 | Rayın sonu | Çok zor | Düğme ve bariyer + Raylı vida | Düğmeyi basılı bırak. Raylı kolun ucuna manevra alanı aç, ekseni kaydır ve geniş yayı kazı. |
| 91 | Bir zincir daha | Normal | Zincir | Tek zincirin gerilme sınırını hatırlat. Uzak ucu içeri alarak merkezi serbest bırak. |

### 92–100 · İki zincir ve final

| No | Taslak adı | Zorluk | Kural | Hedeflenen karar veya çözüm |
|---:|---|---|---|---|
| 92 | İki zincir | Normal | Çoklu zincir | Merkezden iki ayrı zincir çıkar. Biri gevşek başlar. Gergin olanı ayarlayıp merkezi tamamla. |
| 93 | İki ayrı ayar | Normal | Çoklu zincir | İki yan ucu da merkeze yaklaştır. Ortadaki kol tamamlandığında iki zincir birlikte düşsün. |
| 94 | Dış destek | Zor | Çoklu zincir | Serbest kol, zincirin sağ ucunu engelliyor. Kolu yana çek, sağ ucu merkeze yaklaştır, sonra sol ucu ayarla. |
| 95 | Donmuş uç | Çok zor | Buz + Çoklu zincir | Önce küçük yan kolu park et. İlk turla zincirin donmuş ucunu serbest bırak, iki ucu sırala ve merkezden bitir. |
| 96 | Nefes payı | Normal | Dişliler | İki kolay dış turdan sonra dişli çifti tablonun merkezini tek hareketle açsın. |
| 97 | Kilidi çöz | Normal | Anahtar + Çoklu zincir | Görünür anahtarla kilitli yan kolu aç. İki zinciri gevşetip merkezi çevir. |
| 98 | Açık tut | Zor | Düğme ve bariyer + Çoklu zincir | Düğmeyi bağımsız kolla tut. Bariyer açılınca ikinci ucu birinciye göre ayarla. |
| 99 | Son hazırlık | Normal | Anahtar | Dıştaki iki serbest turdan sonra görünür anahtarın içteki kolu açtığını yeniden göster. |
| 100 | Büyük restorasyon | Çok zor | Anahtar + Dişliler + Çoklu zincir | Dişli çiftini kısmen çevirip anahtarı al. Açılan yan kolu ve diğer bağlı kolu merkeze yaklaştır. Merkezin tam turuyla iki zinciri düşür. Kalan kolları bitirip en uzun kolla resmi tamamla. |

## 7. Yeni bölüm tasarlama ve doğrulama

### Bir bölüm için istenen çıktı

```text
Bölüm numarası ve kısa Türkçe ad
Öğretilecek karar / önceki bölümden farkı
Oyuncuya tek cümlelik ipucu
Vida sayısı / toplam bıçak sayısı / özel kurallar
#1  (x, y, yarıçap, başlangıç derecesi)  bıçak sayısı, varsa kısıt
#2  ...
Bağlantılar ve hedefler (grup numaraları, konumlar, uzunluklar, yönler)
Başlangıçta hangi gruplar hangi yönde tamamlanabiliyor?
Hangi bıçak hangi yolu kapatıyor, nasıl açılıyor?
Örnek rota ve park açıları / varsa ikinci geçerli açılış
Bir yanlış hamleden sonra toparlanma yolu
Elle açılan ekran yüzdesi, ekran ölçüsü ve ölçüm yöntemi
Test durumu, doğrulanamayan noktalar ve gerekirse düzeltme
```

### Tasarım sırası

1. Önce tek cümlelik bulmacayı yaz. Örneğin “Üstteki kısa kolu yarım bırakınca ortadaki uzun kol alttaki buzu çözecek kadar dönebiliyor.”
2. Ana dönüş alanlarını yerleştir. Geniş diski mümkünse ekranın uzun ekseninde diğer disklerle dengele. Sonra hedeflenen temasları başlangıç açılarıyla kur.
3. Başlangıcı çöz. Her hareketli grubu temiz bir kopyada iki yönde dene. Tamamlanabilenleri, yalnız kısmen dönebilenleri ve ilk engelleri yaz. Tek yönlü grupta yasak yönü ayrıca test et.
4. Sürekli hareket yolunu doğrula. Sadece ilk ve son konumun boş olması yetmez. Bir park açısının birkaç derece öncesi ve sonrasını da dene. Çok hassas tek noktada çalışan düzeni genişlet.
5. Oyuncunun başka bir sırayla başladığı durumu dene. Özellikle tek yön, zincir ve düğmede kendini kalıcı kilitleyen durumlar ara. Bir başarılı rota, tüm ara durumların çözülebildiğini kanıtlamaz.
6. Başlangıç, kritik ara konum ve son kazınmış alanı telefonda okunacak ölçekte kıyasla. Kalan büyük boşlukları, çentik ve menü yakınındaki uçları, gömülü tutamakları kontrol et. Yeni kuralı açıklayan ipucunu en son yaz.

### Unity projesine erişimi olan sohbet için

Proje kökü `/Volumes/Resources/projects/rotate-carve`. Başka bilgisayarda aşağıdaki göreli yollar yeterli. Sahne `Assets/RotateCarve/RotateCarve.unity`. Kodun ana dizini `Assets/RotateCarve/Scripts/`. Eski `README.md` ve `PROJE_DEVIR.md` kare prototip döneminden bilgiler içerebilir. Güncel kampanya ve test dosyalarını önce oku.

| Dosya | Bakılacak davranış |
|---|---|
| `Campaign.cs` | `stages`, `Stage.CreateArms()`, `GuideArm`, bölüm adları ve ipuçları. |
| `Board.cs` | `Arm`, `Pick`, `Move`, `CheckBlade`, `Hint`, buz ve zincir, tamamlama. |
| `Mechanics.cs` | Prototiplerdeki özel kurallar ve engeller. Birçok koşul doğrudan `PrototypeIndex` ve sabit grup numaralarına bağlı. |
| `RotateCarveGame.cs` | `Load`, `Press`, `Slide`, `ScraperDrag`, `FitScreen`, `ExpandedBoard`, arayüz, geçiş ve kayıt. |
| `PaintMask.cs` | Kazınan alan, çoklu bıçak sektörleri ve raylı eksenin geride bıraktığı iz. |
| `WiperMesh.cs`, `WiperView.cs`, `TurnGuide.cs` | 3D model, görsel tutamak ve öğretici hareket. |
| `MechanismView.cs`, `MechanismMesh.cs`, `ChainMesh.cs`, `IceShell.cs` | Özel kuralların görünümü. |
| `Assets/Editor/BoardChecks.cs` | Kampanya sayıları, serbest başlangıçlar, park hareketleri ve tüm çözüm rotaları. |

**Kampanyaya eklerken**

- `new Board(0)` gerçek bölüm 1, `new Board(0, prototype: true)` kare test tahtası 1. Bölüm ve grup indeksleri kodda 0’dan, oyuncu arayüzünde 1’den başlar. Editör önizlemesinde `prototypeBoards = false`, `startLevel` oyuncunun gördüğü numaradır.
- Güncel `Stage` bir buz indeksi ve en fazla bir çok bıçaklı grup seçimi alıyor. Birden fazla çoklu grup, birden fazla buz veya özel kurallar gerekirse önce veri yapısını genişlet. Kampanya tanımını prototip numarasıyla eşleme. Özel kuralları ilgili vida ve bağlantı verisine bağla. Oynanış, görsel, ipucu ve gerekiyorsa boya maskesi birlikte çalışmalı.
- `.OneWay(index, sign)` sıfır tabanlı gruba +1 saat yönü veya −1 tersi kısıtı verir. Varsayılan iki yön de serbest. 16–25’te iki tek yönlü grubun birbirini veya aynı komşuyu kıstırmasını önlemek için dönüş disklerini kontrol et. `.Link(near, far, length)` tek zincir ekler. İlk bağlantı vidadan 14, ikinci bağlantı uçtan 13 birim içeridedir. İki indeks de sıfırdan başlar. Zincir boyunu ilk konuma göre ve gevşetme hamlesiyle dene.
- `GuideArm` bugün 1, 2, 3, 4, 8, 16 ve 26’da sırasıyla 1, 1, 1, 6, 8, 1 ve 1 numaralı grubu gösterir. Mevcut eğitici serbest dönüş bekliyor. Kısmi park gerektiren ilk hamleye otomatik tam tur işareti koyma. İlk seçimin buzlu veya kilitli olmadığını kontrol et.
- Yeni bölümleri eklerken `BoardChecks.CheckCampaign()` içindeki `counts`, `openers`, buz beklentisi ve `StartLevel` rotalarını birlikte güncelle. Tek yönlü gruplarda ters yönde sıfır ilerlemeyi, zincirde bağlı olmayan bir grubun zinciri koparmadığını doğrula. `Park` ve rota sürüklemeleri 5° adımlı. Başka açı gerekiyorsa son kalan adımı da test et.
- `BoardChecks.CheckCampaign()` kampanyayı, `BoardChecks.Run()` ayrıca çoklu boya, sürükleme ve prototipleri sınar. Menü karşılığı `Rotate Carve/Check puzzles`. Başarı kaydı `ROTATE_CARVE: Board checks passed`. Unity’yi öne getirmeden arka planda mevcut MCP bağlantısını kullan. Bu belgede aktarılan testler geçmiş kampanyaya aittir. Yeni bölümler için testleri yeniden çalıştır.
- Ekran yüzdesini ölçerken çözümden sonra `PaintMask.Refresh(board)` çağır. Her ekran örneğini o kadrajın `_Window` dönüşümüyle tahta koordinatına çevir. Yalnız tahta içinde kalan ve `IsCleared` döndüren örnekleri say, tüm ekran örneği sayısına böl. `IsCleared` tahta dışına da doğru dönebildiği için sınır kontrolü önemli. Disk alanlarını ayrı ayrı toplama.
- Yeni son bölümden sonraki geçişi, yeniden başlatmayı ve kayıt davranışını kontrol et. Kullanıcının diğer değişikliklerini koru. Sadece bölüm tasarımı istenmişse sahne, model, kamera veya kontrol kodunda değişiklik yapma.

**Oyun testi gözlemleri.** İlk anlamlı harekete kadar geçen süreyi, ilk tamamlanan grubu, kol değiştirme sayısını, aynı noktadaki çarpışmaları ve yeniden başlatmaları izle. 4’te aynı engele tekrar tekrar çarpılıyorsa park alanını büyüt. 8’de buzlu kola sürekli dokunuluyorsa serbest kolu daha görünür kıl. 14’te altı benzer park işi yoruyorsa geçitlerden birinin çözümünü farklılaştır. Bunlar gözlem önerileridir, toplanmış oyuncu verisi değildir.

## Ek A · İlk 30 bölümün tam yerleşimleri

Aşağıdaki blok `Campaign.stages` dizisinin içeriğidir. Projesiz çalışırken de her satırı yukarıdaki koordinat kurallarıyla okuyabilirsin. İlk üç alan ad, ipucu, buzlu grubun **sıfır tabanlı** indeksidir. `-1` buz yok demektir. Varsa `(index: i, blades: n)` bir sonraki koordinat listesindeki i indeksli grubun bıçak sayısını değiştirir. Örneğin 10’da buz indeksi ve çoklu grubun indeksi 2, yani üçüncü vida. Geri kalan her dörtlü bir vidadır.

```csharp
// Bölüm 1
new("İki büyük daire", "İki kazıyıcıyı da birer tur döndür.", -1,
    (160,206,147,45), (160,515,147,-135)),

// Bölüm 2
new("Küçük ada", "İstediğin koldan başla.", -1,
    (139,202,132,35), (261,353,48,-148), (158,539,151,-37)),

// Bölüm 3
new("İlk temas", "Ortaya yer açmak için dıştaki kolları döndür.", -1,
    (160,185,137,95), (96,359,89,175), (224,359,89,-180),
    (160,533,137,-95)),

// Bölüm 4
new("Yarım bırak", "Bir kolu biraz çevirip bırak.", -1,
    (86,131,77,75), (232,129,75,155), (158,298,149,-65),
    (84,461,75,-95), (232,456,75,-175), (101,574,92,100),
    (219,578,88,-100)),

// Bölüm 5
new("İkili kazıyıcı", "İki uç birlikte döner. Yarım tur yeter.", -1, (index: 4, blades: 2),
    (102,157,92,30), (221,156,91,-145), (90,287,80,-65),
    (241,274,71,-100), (161,441,151,-50), (88,607,78,-165),
    (237,610,75,-165)),

// Bölüm 6
new("Beşli döngü", "Üstteki beş koldan birini yana çek.", -1,
    (99,154,91,0), (223,141,78,115), (82,274,74,-65),
    (237,239,64,65), (181,357,111,-110), (83,441,75,40),
    (235,478,66,60), (100,573,92,-105), (225,589,76,-165)),

// Bölüm 7
new("Önce yer aç", "Bir kolu yana çekip komşusuna yer aç.", -1,
    (160,169,153,90), (83,341,76,120), (237,329,76,-115),
    (83,453,76,-25), (226,440,87,-80), (86,565,79,30),
    (226,557,87,-180)),

// Bölüm 8
new("Buz ve üç kol", "Buzu kır. Üçlü kazıyıcı 120° döner.", 0, (index: 4, blades: 3),
    (99,142,85,-45), (209,147,90,55), (89,279,75,-175),
    (237,257,62,75), (181,353,93,5), (87,436,73,-65),
    (235,451,64,125), (103,554,89,-95), (214,558,85,-55)),

// Bölüm 9
new Stage("Dört düğüm", "Üç kolu bitir, sonra buzu aş.", 5,
    (92,126,76,130), (228,126,76,50), (87,222,73,-35),
    (233,222,73,150), (93,316,75,65), (227,316,75,120),
    (93,410,75,55), (227,410,75,-40), (87,504,73,95),
    (233,504,73,75), (92,600,76,-65), (228,600,76,-100)).ThawAfter(3),

// Bölüm 10
new Stage("Dörtlü kazıyıcı", "Altta iki kol bitir. Dörtlüye 90° yeter.", 2, (index: 2, blades: 4),
    (89,142,82,-25), (231,142,82,75), (160,302,148,-26),
    (102,458,94,1), (218,458,94,120), (160,569,106,-116)).ThawAfter(2),

// Bölüm 11
new("Karşı akış", "İkili kolu yana çek, üst geçidi aç.", -1, (index: 2, blades: 2),
    (92,162,59,-5), (206,184,81,85), (140,302,107,-80),
    (180,424,107,70), (121,538,88,-95), (235,574,52,-155)),

// Bölüm 12
new Stage("Dar köşe", "Üç kol bitir. Buzlu köşeyi aç.", 4,
    (104,170,97,-40), (223,153,80,130), (78,309,71,90),
    (229,295,74,20), (179,376,69,-55), (81,457,74,100),
    (233,451,70,55), (87,600,80,-65), (206,583,97,-80)).ThawAfter(3),

// Bölüm 13
new Stage("Çifte çıkış", "İki kolu bitir, üçlü kolu çöz.", 2, (index: 2, blades: 3),
    (116,198,82,40), (236,172,56,145), (177,320,115,110),
    (108,438,74,145), (240,445,52,-65), (107,574,73,30),
    (210,565,82,-70)).ThawAfter(2),

// Bölüm 14
new("Çapraz geçiş", "Sağ alttan başla. Çiftleri sırayla ayır.", -1,
    (74,143,66,160), (161,125,48,0), (245,141,63,170),
    (142,234,59,-155), (233,265,75,-150), (69,273,61,85),
    (156,353,49,-65), (245,397,63,-70), (73,379,65,-45),
    (174,467,57,85), (240,530,68,-100), (82,492,74,35),
    (96,604,88,-115), (240,624,68,10)),

// Bölüm 15
new Stage("Buzlu merkez", "Dört kol bitir. Merkezdeki buzu kır.", 4, (index: 4, blades: 4),
    (101,142,84,90), (222,147,89,100), (82,246,65,-120),
    (231,291,80,-70), (134,347,91,-45), (99,456,82,90),
    (245,443,66,70), (102,576,85,-5), (228,578,83,150)).ThawAfter(4),

// Bölüm 16
new Stage("Okun izi", "Üstte saat yönünde, altta tersine çevir.", -1,
    (160,204,150,25), (160,517,150,-155))
    .OneWay(0, 1).OneWay(1, -1),

// Bölüm 17
new Stage("Arkadaki kol", "Ortadaki okun yolunu iki uçtan aç.", -1,
    (105,150,82,-5), (212,153,85,135), (160,350,137,-110),
    (104,550,81,-90), (211,545,86,-85))
    .OneWay(2, -1),

// Bölüm 18
new Stage("Tek geçit", "Oklu kola yer açmak için komşusunu çek.", -1,
    (101,150,90,-23), (220,149,89,170), (94,285,83,0),
    (227,287,82,-70), (94,431,83,60), (218,424,91,105),
    (102,580,91,-125), (216,578,93,-70))
    .OneWay(0, 1).OneWay(6, -1),

// Bölüm 19
new Stage("Ters akıntı", "Büyük kollar zıt yönde döner.", -1,
    (160,197,151,112), (55,336,48,120), (265,383,48,140),
    (160,522,151,-40))
    .OneWay(0, 1).OneWay(3, -1),

// Bölüm 20
new Stage("Buzlu dönüş", "Üç kol bitir. Okların yönüne dikkat et.", 4,
    (107,144,91,-138), (224,142,89,-155), (97,276,81,-10),
    (232,280,81,-120), (99,398,83,-110), (226,420,87,80),
    (72,500,56,70), (214,563,99,-105), (82,596,66,-120))
    .OneWay(0, 1).OneWay(7, -1).ThawAfter(3),

// Bölüm 21
new("Serbest tur", "En geniş yaydan başlayabilirsin.", -1, (index: 3, blades: 2),
    (156,226,145,-170), (78,379,67,115), (230,378,71,160),
    (156,531,145,-170)),

// Bölüm 22
new Stage("Önce dış halka", "İki kolu bitir. İkiliye yer aç.", 3, (index: 4, blades: 2),
    (99,162,91,-20), (211,158,87,95), (81,278,73,95),
    (230,276,68,115), (153,430,145,-105), (80,594,72,-25),
    (221,589,77,-30))
    .OneWay(0, -1).ThawAfter(2),

// Bölüm 23
new Stage("Merkezden kenara", "Dört kol bitir. Buzdaki oku serbest bırak.", 4,
    (97,134,81,130), (216,149,96,55), (80,249,64,-70),
    (233,279,79,-125), (138,363,105,135), (81,476,65,130),
    (235,444,77,60), (98,578,82,155), (220,568,92,-110))
    .OneWay(4, 1).ThawAfter(4),

// Bölüm 24
new Stage("İki çift", "Oklu kolları yarıda bırakıp geçit aç.", -1,
    (99,179,87,25), (209,178,86,60), (94,321,82,-15),
    (219,311,76,135), (95,451,83,95), (215,446,80,120),
    (98,587,86,-75), (211,589,84,-85))
    .OneWay(3, -1).OneWay(6, 1),

// Bölüm 25
new Stage("Üç ok", "Üç okun yolunu sırayla aç.", -1,
    (95,107,82,5), (221,114,89,100), (84,220,71,-110),
    (232,225,81,-180), (93,331,80,85), (233,343,77,80),
    (98,456,85,-120), (223,456,87,-120), (75,571,62,162),
    (246,570,64,-180), (159,586,48,20))
    .OneWay(0, 1).OneWay(5, -1).OneWay(8, 1),

// Bölüm 26
new Stage("İlk zincir", "Üst kolu tamamla. Zincir kopacak.", -1,
    (159,204,147,-35), (160,513,148,-103))
    .Link(0, 1, 212),

// Bölüm 27
new Stage("Biraz yaklaş", "Sağ üstteki zincirli ucu sola yaklaştır.", -1,
    (91,163,83,-20), (228,166,79,110), (158,358,149,-55),
    (98,545,90,-90), (208,594,99,-95))
    .Link(0, 1, 126),

// Bölüm 28
new Stage("Kısa mesafe", "Zincirli ucu merkeze yaklaştırıp bırak.", -1,
    (103,136,94,-30), (218,128,88,80), (89,287,80,20),
    (228,292,78,-115), (97,417,88,-40), (216,421,90,170),
    (94,564,85,-20), (219,562,87,160))
    .Link(2, 3, 125),

// Bölüm 29
new Stage("Yol kenarı", "Üst yayı aç. Zincirin sağ ucunu içeri al.", -1,
    (159,176,148,115), (85,370,74,-15), (222,387,85,125),
    (107,539,96,-15), (224,552,83,155))
    .Link(1, 2, 122),

// Bölüm 30
new Stage("Dar yay", "Üstte iki geçit açıp zinciri gevşet.", -1,
    (89,163,80,60), (227,164,81,-155), (89,270,80,-100),
    (229,271,79,-85), (91,375,81,25), (229,379,79,-115),
    (92,489,83,120), (228,489,80,-180), (94,611,85,15),
    (224,612,84,-85))
    .Link(4, 5, 124)
```
