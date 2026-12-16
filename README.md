# Rotate Carve · Sır Altı

Unity 6000.4.0f1 ile yapılmış üç bölümlü kazıma bulmacası. Oyun C# ve Unity UI ile çalışır. Çalışırken internet bağlantısı gerekmez.

## Çalıştırma

1. Yeni bir klonda Git LFS kurulu olmalı. Gerekiyorsa proje kökünde `git lfs install --local` ve `git lfs pull` çalıştırın.
2. Unity Hub üzerinden bu klasörü açın. Başlangıç sahnesi [RotateCarve.unity](Assets/RotateCarve/RotateCarve.unity).
3. Game görünümünde dikey bir en boy oranı seçip Play'e basın. Arayüz ve oyun alanı sahne çalıştığında oluşturulur.

Fareyle veya parmakla sileceği sabit vida çevresinde döndürün. Boşluk tuşu bir sonraki sileceği seçer, sağ ve sol oklar hareket ettirir. Aynı bölgeden tekrar geçmek dereceyi artırmaz. İlk tamamlanan tur, varsa zinciri kaldırır. İpucu, önce başka bir sileceği oynatmanız gerekiyorsa yönü ve açıyı gösterir.

## Proje düzeni

- [Board.cs](Assets/RotateCarve/Scripts/Board.cs) bölüm verilerini, çarpışmaları, ilerlemeyi ve ipuçlarını yönetir. Ölçüler 320 × 320 alanda tanımlıdır.
- [RotateCarveGame.cs](Assets/RotateCarve/Scripts/RotateCarveGame.cs) arayüzü, girişleri ve geçişleri bağlar. Silecek atlasındaki satırlar bölüm ve silecek sırasını, üç sütun normal, seçili ve çarpışma görsellerini izler.
- [PaintMask.cs](Assets/RotateCarve/Scripts/PaintMask.cs) ve [Paint.shader](Assets/RotateCarve/Paint.shader) kazınan boyayı ve kırık kenarları işler. [Chips.cs](Assets/RotateCarve/Scripts/Chips.cs) döküntüleri, [CarveSound.cs](Assets/RotateCarve/Scripts/CarveSound.cs) sesleri üretir.
- Unity menüsünden **Rotate Carve → Check puzzles** ile çarpışma, geri dönüş ve üç çözüm yolunu kontrol edin. Başarı halinde Console'da `ROTATE_CARVE: Board checks passed` görünür.

## Tablolar

Prototiple aynı kamu malı eserler kullanılır. Görsel kaynakları Wikimedia Commons'tadır.

1. Vincent van Gogh, [Yıldızlı Gece](https://commons.wikimedia.org/wiki/File:Van_Gogh_-_Starry_Night_-_Google_Art_Project.jpg)
2. Johannes Vermeer, [İnci Küpeli Kız](https://commons.wikimedia.org/wiki/File:Johannes_Vermeer_-_Girl_with_a_Pearl_Earring_-_670_-_Mauritshuis.jpg)
3. Gustav Klimt, [Öpücük](https://commons.wikimedia.org/wiki/File:Klimt_-_The_Kiss.jpg)

