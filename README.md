# Rotate Carve · Sır Altı

Unity 6000.4.0f1 ile yapılmış 30 bölümlü çim kesme bulmacası. Oyun C# ve Unity UI ile çalışır. Çalışırken internet bağlantısı gerekmez.

## Çalıştırma

1. Yeni bir klonda Git LFS kurulu olmalı. Gerekiyorsa proje kökünde `git lfs install --local` ve `git lfs pull` çalıştırın.
2. Unity Hub üzerinden bu klasörü açın. Başlangıç sahnesi [RotateCarve.unity](Assets/RotateCarve/RotateCarve.unity).
3. Game görünümünde dikey bir en boy oranı seçip Play'e basın. Arayüz ve oyun alanı sahne çalıştığında oluşturulur.

Kesicinin koluna ya da bıçağına dokunun veya fareyle tıklayın. Beklerken uçtaki bıçaklar çimi kesmeden yavaşça döner. İlk dokunuş bıçakları hızlandırır ve kolu saat yönünde çalıştırır. Kendi dairesindeki son çim biçildiği anda kesici kaybolur. Diğer kesiciler bu alanı tamamen biçerse hiç dokunmadığınız kesici de otomatik olarak kaybolur. Çim varken bir engele çarparsa geri sekip durur. Aynı kesiciye tekrar dokunarak ters yönde çalıştırabilirsiniz. Her çarpışmadan sonra yön değişir. Hareket sırasında aynı kesiciye dokunmak dönüşü kesmez. Aynı yerden geçmek kesilen çim miktarını artırmaz.

Birden fazla kesiciyi aynı anda çalıştırabilirsiniz. Her kesicinin yönü bağımsızdır. İlk bölümde her iki kesiciyi de dokunarak başlatırsınız. İkinci bölümden itibaren son kesici kendiliğinden çalışır ve alanındaki son çimi biçince kaybolur. İki hareketli kesici çarpışırsa ikisi de yön değiştirir. Klavyede Boşluk sonraki kesiciyi seçer, Enter veya ok tuşlarından biri dönüşü başlatır.

İki kesici en fazla 1 saniye arayla alanlarını tamamlarsa **Combo x2** başlar. Kombo yazısı alanını tamamlayan kesicinin merkezinden yukarı süzülerek kaybolur. Tamamlanan her yeni kesici bu süreyi yeniler ve çarpanı bir artırır. Aynı vidaya bağlı bıçaklar tek kesici sayılır. Çarpışma puan kazandırmaz. Kombo yükseldikçe sesler tizleşir ve daha fazla çim havalanır.

Buzlu kesiciyi açmak için üzerinde yazan sayıda grubu tamamlayın. Zincir gerilirse diğer bağlı kola dokunarak yol açın. Bağlı kollardan biri alanını tamamladığında zincir kopar. Duraklatma menüsünden **İpucu** ile sıradaki kesiciyi görebilir, yol tamamen kapanırsa **Baştan** ile bölümü sıfırlayabilirsiniz.

## Kamera

Kamera oyun sırasında tam tepeden bakışa göre 39° eğiktir. Dikey görüş açısı 23°’dir. İlk kesici harekete geçtiğinde kamera 0,20 saniyede %2 yakınlaşır. Eş zamanlı dönüşler ve kombo etkisi bu sınırı aşmaz. Son hareket durunca kamera 0,32 saniyede eski kadrajına döner.

Bölüm sonu kesicisi yolun %30’unu geçtiğinde kamera çimlerin üzerinde yükselmeye başlar. Kesici ekranın altından çıkarken kamera 0°’ye ulaşır ve bölümün görselini tam tepeden gösterir. Yeni bölüm 39° ile başlar.

## 3D modelleri ayarlama

- Play sırasında **Rotate Carve → 3D Wipers → Wiper 1 Pivot → Wiper 1** altındaki Transform değerlerini değiştirin. Zincir için **Chain Pivot → Chain** nesnesini seçin. Oyun, dönüşü ve tamamlanma animasyonunu üstteki Pivot nesnesinde yönetir.
- Kalıcı ayarlar için Play modundan çıkın. **Rotate Carve** nesnesindeki **Rotate Carve Game → 3D Model Scale** bölümünde **Wiper Scale** ve **Chain Scale** değerlerini düzenleyip sahneyi kaydedin. Bu değerler bütün bölümlere uygulanır. Kazıyıcıda X uzunluğu, Y genişliği, Z yüksekliği değiştirir.
- Ölçek yalnızca görünümü etkiler. Kazıma yarıçapı ve çarpışma sınırları `Board.cs` içindeki ölçüleri kullanır.

## Proje düzeni

- [Board.cs](Assets/RotateCarve/Scripts/Board.cs) dönüşü, çarpışmaları, ilerlemeyi ve ipuçlarını yönetir. [Campaign.cs](Assets/RotateCarve/Scripts/Campaign.cs) bölüm yerleşimlerini 320 × 720 alanda tanımlar.
- [RotateCarveGame.cs](Assets/RotateCarve/Scripts/RotateCarveGame.cs) arayüzü, girişleri ve geçişleri bağlar.
- [WiperMesh.cs](Assets/RotateCarve/Scripts/WiperMesh.cs) kesici kolları ve döner bıçakları bölümdeki yarıçaplara göre üretir. `GrassHeightScale` uzun çimin boyunu, `KnifeHeight` bıçakların çime ne kadar gömüldüğünü ayarlar. [ChainMesh.cs](Assets/RotateCarve/Scripts/ChainMesh.cs) hareketli bağlantılar arasında metal halkaların salınımını ve kopuşunu çizer. Zincirin uzunluk sınırını `Board.Tether` hesaplar.
- [IceShell.cs](Assets/RotateCarve/Scripts/IceShell.cs) buz kabuğunu çokgenlere ayırır. [Ice.shader](Assets/RotateCarve/Ice.shader) yarı saydam yüzeyleri ve kırılma parlamasını çizer. Kilit ve açılma koşulu `Board` içindedir.
- [Chips.cs](Assets/RotateCarve/Scripts/Chips.cs) biçilen sapın rengini alıp parçaları bıçak yüksekliğinden savurur. [GrassPalette.cginc](Assets/RotateCarve/GrassPalette.cginc) çimlerin kesicinin önünde yatmasını ve arkasında toparlanmasını hem Minions Art ile hem de alternatif çizim yönteminde yönetir.
- [WiperView.cs](Assets/RotateCarve/Scripts/WiperView.cs) kesicileri çimlerle aynı kamerada çizer. Uzun çimler gövdenin alt yarısını örter, kesimle birlikte metal kenarlar görünür. [Wiper.shader](Assets/RotateCarve/Wiper.shader) yüzeyleri ve temas gölgesini işler. Play modunda modelleri **Rotate Carve → 3D Wipers** altında inceleyebilirsiniz.
- [PaintMask.cs](Assets/RotateCarve/Scripts/PaintMask.cs) bıçakların fiziksel olarak biçtiği alanı tutar. Renk sınırları kesicilerin hareketini veya tamamlanma koşullarını etkilemez.
- [GrassField.cs](Assets/RotateCarve/Scripts/GrassField.cs) her çim sapının bıçak düzlemiyle kesiştiği noktayı kesim maskesine yansıtır. Bu sayede perspektif kamerada kesilen alan bıçakla aynı hizada kalır. Oyuncunun bıçakları her sapı kendi boyuna orantılı olarak kısaltır. Kısa çim daha koyudur ve uzun çimler sınırda gölge bırakır. Bölüm sonunda uzun kesici hem görselin üzerindeki hem de çevresindeki çimi aynı kısa boya indirir.
- Unity menüsünden **Rotate Carve → Check puzzles** ile çarpışma, geri dönüş, zincir gerilimi, kopma, buz kilidi, kombo zamanlaması, bölüm görsellerini ve 30 bölümün dokunma sıralarını kontrol edin. Başarı halinde Console'da `ROTATE_CARVE: Board checks passed` görünür.

## Bölüm görselleri

[Campaign.cs](Assets/RotateCarve/Scripts/Campaign.cs) her bölümü [GrassMotifs](Assets/RotateCarve/Art/Resources/GrassMotifs) klasöründeki bir görselle eşleştirir. Bölüm değiştirilince `GrassField` yeni görseli zemine, çimlere ve uçuşan parçalara bağlar, önceki dokuyu bellekten çıkarır. Bir bölümü tekrar açınca aynı görsel gelir.

| Bölüm | Görsel | Bölüm | Görsel | Bölüm | Görsel |
| ---: | --- | ---: | --- | ---: | --- |
| 1 | Tavşan | 11 | Koala | 21 | Penguen |
| 2 | Yavru tilki | 12 | Çilek | 22 | Ananas |
| 3 | Sıcak hava balonu | 13 | Deniz feneri | 23 | Çaydanlık |
| 4 | Baykuş | 14 | Ördek yavrusu | 24 | Bal arısı |
| 5 | Ayçiçeği | 15 | Fotoğraf makinesi | 25 | Masal şatosu |
| 6 | Yelkenli | 16 | Deniz kaplumbağası | 26 | Fil yavrusu |
| 7 | Panda | 17 | Mantar | 27 | Laleler |
| 8 | Kap kek | 18 | Gitar | 28 | Hazine sandığı |
| 9 | Kelebek | 19 | Kedi yavrusu | 29 | Papağan |
| 10 | Roket | 20 | Yel değirmeni | 30 | Taç |

## Çim ve kesim

[GrassPalette.cginc](Assets/RotateCarve/GrassPalette.cginc) uzun çimlerde görselin renklerini tutamlara ortalama %25 oranında dağıtır ve ayrıntıları yumuşatır. Çevredeki çimler yeşil kalır.

30 bölümün tamamında kesici kolu engel yoksa bir turu yaklaşık 1,80 saniyede tamamlar ve yoğun çim parçaları savurur. Minions Art’ın varsayılan ayarında her tutamda 8 sap bulunur. Alternatif çizim yönteminde tutam başına 6 sap vardır. Rüzgâr komşu tutamları birlikte eğer. Kesim sınırında uzun çimler kısa çimlere gölge düşürür.

İlk kesimden sonra her sapın başlangıç boyunun %42’si kalır. Bölüm sonu kesicisi aynı sapları 6,5 oyun birimine indirir. İki kesimde de görselin renk katkısı %56’dır. Köklerin yerleri ve koyu zemin rengi sabit kalır. Saplar kısaldıkça kökler daha fazla ışık alır.

Editördeki ayrı prototip tahtaları önceki çim görünümünü ve yaklaşık 1,53 saniyelik tam tur süresini korur.

 Prototipteki kamu malı tabloların kaynakları Wikimedia Commons'tadır.

1. Vincent van Gogh, [Yıldızlı Gece](https://commons.wikimedia.org/wiki/File:Van_Gogh_-_Starry_Night_-_Google_Art_Project.jpg)
2. Johannes Vermeer, [İnci Küpeli Kız](https://commons.wikimedia.org/wiki/File:Johannes_Vermeer_-_Girl_with_a_Pearl_Earring_-_670_-_Mauritshuis.jpg)
3. Gustav Klimt, [Öpücük](https://commons.wikimedia.org/wiki/File:Klimt_-_The_Kiss.jpg)
