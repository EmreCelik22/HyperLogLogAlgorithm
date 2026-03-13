using System;
using System.Security.Cryptography;
using System.Text;
using System.Linq;

public class HyperLogLog
{
    private readonly int p;         // Kova indeksini belirleyecek bit sayısı
    private readonly int m;         // Toplam kova sayısı (2^p)
    private readonly double alpha;  // Hash çakışmalarını önleyen düzeltme sabiti

    // Rekorları tuttuğumuz kovalar. 
    // 32-bit hash kullandığımız için maksimum rekor 33 olabilir, bu yüzden 'byte' tipi bellek açısından en verimlisidir.
    private readonly byte[] registers;

    public HyperLogLog(int p)
    {
        if (p < 4 || p > 16)
            throw new ArgumentException("p değeri 4 ile 16 arasında olmalıdır.");

        this.p = p;
        this.m = 1 << p; // Bit kaydırma ile 2^p hesaplama (Örn: p=14 ise m=16384)
        this.registers = new byte[this.m]; // Tüm kovalar başlangıçta 0 değerini alır

        // Alpha sabitinin matematiksel olarak belirlenmesi
        if (m == 16) alpha = 0.673;
        else if (m == 32) alpha = 0.697;
        else if (m == 64) alpha = 0.709;
        else alpha = 0.7213 / (1.0 + 1.079 / m);
    }
    
    // 1. YÜKSEK KALİTELİ HASH FONKSİYONU
    // Gelen veriyi 32-bitlik işaretsiz tam sayıya (uint) çevirir.
    private uint GetHash(string item)
    {
        using (MD5 md5 = MD5.Create())
        {
            byte[] inputBytes = Encoding.UTF8.GetBytes(item);
            byte[] hashBytes = md5.ComputeHash(inputBytes);
            // MD5'in ürettiği hash'in sadece ilk 4 byte'ını alarak 32-bitlik uint elde ediyoruz
            return BitConverter.ToUInt32(hashBytes, 0);
        }
    }

    // ARDIŞIK SIFIR SAYMA (Rekor Belirleme)
    private byte GetRho(uint w)
    {
        // Eğer tüm bitler sıfırsa, maksimum değeri döndür
        if (w == 0) return (byte)(32 - p + 1);

        byte rho = 1;
        // En sağdaki bit 0 olduğu sürece sayacı artır ve bitleri sağa kaydır
        while ((w & 1) == 0)
        {
            rho++;
            w >>= 1;
        }
        return rho;
    }

    // 2. VERİYİ KOVALARA DAĞITMA VE GÜNCELLEME
    public void Add(string item)
    {
        uint x = GetHash(item);

        // İlk p biti kova indeksi (j) olarak al
        uint j = x >> (32 - p);

        // Kalan (32 - p) biti, ardışık sıfırları sayacağımız değer (w) olarak al
        uint w = x & ((1u << (32 - p)) - 1);

        // Ardışık sıfır rekorunu bul
        byte rho = GetRho(w);

        // Mevcut kovanın rekoru ile yeni rekoru kıyasla, büyük olanı sakla
        registers[j] = Math.Max(registers[j], rho);
    }

    // 3. TAHMİN VE DÜZELTME FAKTÖRLERİ (Harmonik Ortalama)
    public long Count()
    {
        double zInverse = 0.0;

        // Tüm kovaları dönerek harmonik ortalamanın paydasını hesapla
        foreach (byte r in registers)
        {
            zInverse += Math.Pow(2.0, -r);
        }

        // Ham Tahmin (E) formülü
        double E = alpha * m * m / zInverse;

        // KÜÇÜK VERİ DÜZELTMESİ (Linear Counting)
        if (E <= 2.5 * m)
        {
            // LINQ kullanarak değeri 0 olan (boş) kova sayısını bul
            int V = registers.Count(r => r == 0);
            if (V > 0)
            {
                // Boş kova formülü: m * ln(m / V)
                return (long)(m * Math.Log((double)m / V));
            }
        }
        // BÜYÜK VERİ DÜZELTMESİ (32-bit sınırına yaklaşırken)
        else if (E > (1L << 32) / 30.0)
        {
            return (long)(-(1L << 32) * Math.Log(1.0 - (E / (1L << 32))));
        }

        return (long)E;
    }

    // 4. BİRLEŞTİRİLEBİLİRLİK (Merge Özelliği)
    public HyperLogLog Merge(HyperLogLog other)
    {
        if (this.p != other.p)
            throw new ArgumentException("Birleştirilecek yapıların p değerleri (kova sayıları) aynı olmalıdır.");

        HyperLogLog mergedHll = new HyperLogLog(this.p);

        // Her iki HLL yapısının kovalarını gez ve sadece en yüksek rekorları yeni yapıya aktar
        for (int i = 0; i < this.m; i++)
        {
            mergedHll.registers[i] = Math.Max(this.registers[i], other.registers[i]);
        }

        return mergedHll;
    }
}

class Program
{
    static void Main()
    {
        // 14 bitlik (16384 kova) bir HLL yapısı oluşturuyoruz
        HyperLogLog hll1 = new HyperLogLog(14);
        HyperLogLog hll2 = new HyperLogLog(14);

        int gercekFarkliElemanSayisi = 50000;

        Console.WriteLine("Veriler HLL'ye ekleniyor...");

        // 1. Sunucuya 0'dan 50.000'e kadar eleman ekleyelim
        for (int i = 0; i < gercekFarkliElemanSayisi; i++)
        {
            hll1.Add("kullanici_" + i);
        }

        // 2. Sunucuya da 25.000'den 75.000'e kadar ekleyelim 
        // (Dikkat: 25.000 tanesi hll1 ile tamamen aynı "kullanici_X" değeri!)
        for (int i = 25000; i < 75000; i++)
        {
            hll2.Add("kullanici_" + i);
        }

        Console.WriteLine($"HLL-1 Tahmini (Gerçekte 50.000): {hll1.Count()}");
        Console.WriteLine($"HLL-2 Tahmini (Gerçekte 50.000): {hll2.Count()}");

        // İki sunucuyu birleştirelim
        HyperLogLog merged = hll1.Merge(hll2);

        // Toplamda 0'dan 75.000'e kadar farklı eleman girdik.
        // Algoritma o kesişen 25.000 kişiyi çift saymamalı!
        Console.WriteLine($"Birleştirilmiş HLL Tahmini (Gerçekte 75.000): {merged.Count()}");
    }
}