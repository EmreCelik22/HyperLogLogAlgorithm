# HyperLogLog - Cardinality Estimation (Küme Büyüklüğü Tahmini)

Bu proje, büyük veri setlerindeki özgün eleman (unique elements) sayısını inanılmaz derecede düşük bir bellek ayak izi ile istatistiksel olarak tahmin eden olasılıksal bir veri yapısı olan **HyperLogLog (HLL)** algoritmasının C# ile sıfırdan gerçeklenmesidir.

Büyük veri analitiğinde "Cardinality Estimation" problemini çözmek amacıyla geliştirilen bu proje, standart `HashSet` gibi veri yapılarının devasa veri setlerinde yarattığı bellek (RAM) darboğazını ortadan kaldırmayı hedefler.

## 🚀 Özellikler ve Tasarım Mimarisi

Bu gerçekleme, orijinal HyperLogLog makalesindeki tüm temel bileşenleri ve optimizasyonları içermektedir:

* **Yüksek Kaliteli Hashing:** Gelen verilerin uniform (tekdüze) dağılımını sağlamak için MD5 tabanlı 32-bit işaretsiz (`uint`) hash fonksiyonu kullanılmıştır.
* **Kovalama (Bucketing):** Veriler $p$ adet bit kullanılarak $m = 2^p$ adet kovaya dağıtılır. Dağıtık veri yapısı varyansı düşürür.
* **Kayıt (Register) Güncelleme:** Hash değerinin kalan bitlerindeki "ardışık sıfırların sayısı" (trailing zeros) hesaplanarak ilgili kovadaki maksimum rekor güncellenir.
* **Harmonik Ortalama:** Şanslı/aykırı (outlier) kovaların tahmini bozmasını engellemek için tüm kova rekorlarının harmonik ortalaması alınır.
* **Düzeltme Faktörleri (Corrections):** * **Küçük Veri Setleri:** Boş kova sayısına (V) dayalı *Linear Counting* algoritması devreye girer.
  * **Büyük Veri Setleri:** 32-bit hash sınırına yaklaşıldığında hash çakışmalarını önlemek için *Large Range Correction* uygulanır.
* **Kayıpsız Birleştirme (Merge):** Dağıtık sistem simülasyonu için, aynı `p` değerine sahip iki farklı HLL yapısı veri kaybı yaşanmadan (`O(m)` zaman maliyetiyle) birleştirilebilir.

## 📊 Teorik Performans ve Hata Analizi

* **Zaman Karmaşıklığı (Time Complexity):** Eleman ekleme (`Add`) ve tahmin (`Count`) işlemleri **O(1)** sabit zamanlıdır.
* **Alan Karmaşıklığı (Space Complexity):** **O(m)**. Örneğin $p=14$ için $m=16384$ kova kullanılır. Her kova sadece 1 byte (`byte[]`) kapladığı için toplam bellek kullanımı yaklaşık **16 KB**'tır.
* **Standart Hata (Standard Error):** Algoritmanın hata payı `1.04 / sqrt(m)` formülü ile hesaplanır. $p=14$ için ortalama hata payı yaklaşık **%0.81**'dir.

## 💻 Kullanım Örneği

```csharp
// 14-bit indeksleme ile (16.384 kova) yeni bir HLL yapısı oluştur
HyperLogLog hll1 = new HyperLogLog(14);
HyperLogLog hll2 = new HyperLogLog(14);

// Sisteme veri ekleme (O(1))
hll1.Add("user_id_101");
hll1.Add("user_id_102");
hll1.Add("user_id_101"); // Tekrar eden veri, sayacı etkilemez

hll2.Add("user_id_103");
hll2.Add("user_id_104");

// Tahmin edilen özgün eleman sayısını alma
long count1 = hll1.Count();
Console.WriteLine($"HLL-1 Tahmini: {count1}");

// İki farklı dağıtık HLL yapısını birleştirme (Merge)
HyperLogLog mergedHll = hll1.Merge(hll2);
long totalCount = mergedHll.Count();
Console.WriteLine($"Birleştirilmiş Toplam Tahmin: {totalCount}");
