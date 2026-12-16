# Rotate Carve · Sır Altı

Unity 6000.4.0f1 ile yapılmış dört bölümlü kazıma bulmacası. Oyun C# ve Unity UI ile çalışır. Çalışırken internet bağlantısı gerekmez.

## Çalıştırma

1. Yeni bir klonda Git LFS kurulu olmalı. Gerekiyorsa proje kökünde `git lfs install --local` ve `git lfs pull` çalıştırın.
2. Unity Hub üzerinden bu klasörü açın. Başlangıç sahnesi [RotateCarve.unity](Assets/RotateCarve/RotateCarve.unity).
3. Game görünümünde dikey bir en boy oranı seçip Play'e basın. Arayüz ve oyun alanı sahne çalıştığında oluşturulur.

Fareyle veya parmakla kazıyıcıyı sabit vida çevresinde döndürün. Boşluk tuşu bir sonraki kazıyıcıyı seçer, sağ ve sol oklar hareket ettirir. Aynı bölgeden tekrar geçmek dereceyi artırmaz. İpucu, önce başka bir kazıyıcıyı oynatmanız gerekiyorsa yönü ve açıyı gösterir.

İkinci ve üçüncü tabloda zincirin bir ucu üst kazıyıcının vidasına, diğer ucu alt kazıyıcının ucuna yakın takılıdır. Zincir gerildiğinde bağlantıları uzaklaştıran hareket durur. Alt kazıyıcıyı çevirerek üsttekine tam tur için yer açın. Bağlı kazıyıcılardan biri turunu tamamlayınca halkalar kopup düşer. Diğer kazıyıcıların turu zinciri etkilemez.

**4. bölümde buzu denemek için** üstteki 4 düğmesine basın. Sağ üstteki buzlu kazıyıcının üzerindeki 1, buzu kırmak için bir tam tur gerektiğini gösterir. Sol üstteki kazıyıcıyı 360° döndürün. Buz parçalandığında sağ üstteki kazıyıcıyı çevirebilirsiniz. Baştan düğmesi buzu geri getirir.

## 3D modelleri ayarlama

- Play sırasında **Rotate Carve → 3D Wipers → Wiper 1 Pivot → Wiper 1** altındaki Transform değerlerini değiştirin. Zincir için **Chain Pivot → Chain** nesnesini seçin. Oyun, dönüşü ve tamamlanma animasyonunu üstteki Pivot nesnesinde yönetir.
- Kalıcı ayarlar için Play modundan çıkın. **Rotate Carve** nesnesindeki **Rotate Carve Game → 3D Model Scale** bölümünde **Wiper Scale** ve **Chain Scale** değerlerini düzenleyip sahneyi kaydedin. Bu değerler bütün bölümlere uygulanır. Kazıyıcıda X uzunluğu, Y genişliği, Z yüksekliği değiştirir.
- Ölçek yalnızca görünümü etkiler. Kazıma yarıçapı ve çarpışma sınırları `Board.cs` içindeki ölçüleri kullanır.

## Proje düzeni

- [Board.cs](Assets/RotateCarve/Scripts/Board.cs) bölüm verilerini, çarpışmaları, ilerlemeyi ve ipuçlarını yönetir. Ölçüler 320 × 320 alanda tanımlıdır.
- [RotateCarveGame.cs](Assets/RotateCarve/Scripts/RotateCarveGame.cs) arayüzü, girişleri ve geçişleri bağlar.
- [WiperMesh.cs](Assets/RotateCarve/Scripts/WiperMesh.cs) çift taraflı metal kazıyıcıları bölümdeki yarıçaplara göre üretir. İki uzun kenar da boyaya doğru eğimlidir. [ChainMesh.cs](Assets/RotateCarve/Scripts/ChainMesh.cs) hareketli bağlantılar arasında metal halkaların salınımını ve kopuşunu çizer. Zincirin uzunluk sınırını `Board.Tether` hesaplar.
- [IceShell.cs](Assets/RotateCarve/Scripts/IceShell.cs) buz kabuğunu çokgenlere ayırır. [Ice.shader](Assets/RotateCarve/Ice.shader) yarı saydam yüzeyleri ve kırılma parlamasını çizer. Kilit ve açılma koşulu `Board` içindedir.
- [PaintCurls.cs](Assets/RotateCarve/Scripts/PaintCurls.cs) yeni kazınan boyayı hareket yönündeki kenarda kıvırır. Kazıma sürerken rulolar biriken boyaya ve geçen süreye göre tek tek kopup dönerek düşer. Boşalan yerde kısa bir aradan sonra yeni bir rulo büyür. Hareket durduğunda veya yön değiştiğinde kalan parçalar da düşer. [PaintCurl.shader](Assets/RotateCarve/PaintCurl.shader) kıvrımlara tahtanın boya dokusunu uygular. Aynı yerden geri geçmek yeni kıvrım oluşturmaz.
- [WiperView.cs](Assets/RotateCarve/Scripts/WiperView.cs) 3D modelleri boya ve çerçeve arasına çizer. [Wiper.shader](Assets/RotateCarve/Wiper.shader) yüzeyleri ve temas gölgesini işler. Play modunda modelleri **Rotate Carve → 3D Wipers** altında inceleyebilirsiniz.
- [PaintMask.cs](Assets/RotateCarve/Scripts/PaintMask.cs) ve [Paint.shader](Assets/RotateCarve/Paint.shader) kazınan boyayı ve kırık kenarları işler. [Chips.cs](Assets/RotateCarve/Scripts/Chips.cs) döküntüleri, [CarveSound.cs](Assets/RotateCarve/Scripts/CarveSound.cs) sesleri üretir.
- Unity menüsünden **Rotate Carve → Check puzzles** ile çarpışma, geri dönüş, zincir gerilimi, kopma, buz kilidi ve dört çözüm yolunu kontrol edin. Başarı halinde Console'da `ROTATE_CARVE: Board checks passed` görünür.

## Tablolar

Prototiple aynı kamu malı eserler kullanılır. Görsel kaynakları Wikimedia Commons'tadır.

1. Vincent van Gogh, [Yıldızlı Gece](https://commons.wikimedia.org/wiki/File:Van_Gogh_-_Starry_Night_-_Google_Art_Project.jpg)
2. Johannes Vermeer, [İnci Küpeli Kız](https://commons.wikimedia.org/wiki/File:Johannes_Vermeer_-_Girl_with_a_Pearl_Earring_-_670_-_Mauritshuis.jpg)
3. Gustav Klimt, [Öpücük](https://commons.wikimedia.org/wiki/File:Klimt_-_The_Kiss.jpg)

4. Buz testi için Yıldızlı Gece yeniden kullanılır.
