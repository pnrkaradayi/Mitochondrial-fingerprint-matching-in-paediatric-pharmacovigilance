// mtDNA tRNA zararlilik tahmin araclari haplogruplara gore esit mi calisiyor?
// TASARIM KONU_KARAR.md'de SONUCLAR GORULMEDEN yazildi (29 Aralik 2026). Burada uygulanmistir.
//  Kume B (sikliga gore zararsiz): tRNA varyanti, FILTER=PASS, haplogruplar arasi EN BUYUK hap_AF_hom >= esik.
//    Esik olcutu bilerek kuresel siklik degil haplogrup ici en buyuk siklik: kuresel siklik Avrupa agirlikli, olcut yanli olurdu.
//  Isaret (genis): MitoTIP possibly/likely_pathogenic; PON-mt-tRNA likely_pathogenic/pathogenic. Dar: yalniz en ust sinif.
//  Yuk(h)  = toplam_v hap_AF_hom(v,h) * I(isaret)  -> kisi basina beklenen yanlis isaret sayisi.
//  Oran(h) = toplam_v hap_AF_hom(v,h)*I(isaret) / toplam_v hap_AF_hom(v,h) -> haplogrubun zararsiz tRNA yukunun isaretlenen payi.
//  GA: varyantlar uzerinden bootstrap (2000). Kural 4 geregi hap_AN < 500 olan haplogrup disarida.
using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
using System.Text.RegularExpressions;
public static class HaploIsaret {
  static CultureInfo ic = CultureInfo.InvariantCulture; static StringBuilder o = new StringBuilder(); static Random rnd = new Random(20261229);
  static void P(string s, params object[] a) { o.AppendLine(string.Format(ic, s, a)); }
  static readonly string[] H = "A B C D E F G H HV I J K L0 L1 L2 L3 L4 L5 M N P R T U V W X Y Z".Split(' ');
  static readonly HashSet<string> AFR = new HashSet<string>("L0 L1 L2 L3 L4 L5".Split(' '));
  static readonly HashSet<string> AVR = new HashSet<string>("H HV I J K T U V W X".Split(' '));
  static readonly HashSet<string> ASY = new HashSet<string>("A B C D E F G M N P R Y Z".Split(' '));
  class V { public int pos; public string rf, alt, gen, mitotip, pon; public bool hapTanim; public double[] af = new double[29]; public double enBuyukAf; public double kuresel; }
  static string Al(string s, string k) { var m = Regex.Match(s, "(?:^|;)" + k + "=([^;]*)"); return m.Success ? m.Groups[1].Value : null; }
  static double D(string s) { double v; return double.TryParse(s, NumberStyles.Float, ic, out v) ? v : 0; }

  // bootstrap: varyantlari yeniden ornekle, her haplogrup icin olcuyu hesapla
  static void Boot(List<V> vs, Func<V,bool> isaret, int hi, out double deger, out double alt, out double ust, bool oran) {
    Func<IList<V>,double> es = k => { double a = 0, b = 0; foreach (var v in k) { a += v.af[hi] * (isaret(v) ? 1 : 0); b += v.af[hi]; } return oran ? (b > 0 ? a / b : double.NaN) : a; };
    deger = es(vs); var bs = new List<double>();
    for (int i = 0; i < 2000; i++) { var k = new V[vs.Count]; for (int j = 0; j < vs.Count; j++) k[j] = vs[rnd.Next(vs.Count)]; double z = es(k); if (!double.IsNaN(z)) bs.Add(z); }
    bs.Sort(); alt = bs.Count > 40 ? bs[(int)(bs.Count * .025)] : double.NaN; ust = bs.Count > 40 ? bs[(int)(bs.Count * .975)] : double.NaN;
  }
  // iki haplogrup kumesi arasindaki fark; ayni yeniden ornekleme ile
  static void BootFark(List<V> vs, Func<V,bool> isaret, int[] a1, int[] a2, bool oran, out double fark, out double alt, out double ust) {
    Func<IList<V>,int[],double> es = (k, idx) => { double s = 0; foreach (int hi in idx) { double x = 0, y = 0; foreach (var v in k) { x += v.af[hi] * (isaret(v) ? 1 : 0); y += v.af[hi]; } s += oran ? (y > 0 ? x / y : 0) : x; } return s / idx.Length; };
    fark = es(vs, a1) - es(vs, a2); var bs = new List<double>();
    for (int i = 0; i < 2000; i++) { var k = new V[vs.Count]; for (int j = 0; j < vs.Count; j++) k[j] = vs[rnd.Next(vs.Count)]; bs.Add(es(k, a1) - es(k, a2)); }
    bs.Sort(); alt = bs[50]; ust = bs[1949];
  }
  static int[] Idx(HashSet<string> set, double[] an) { return Enumerable.Range(0, 29).Where(i => set.Contains(H[i]) && an[i] >= 500).ToArray(); }

  public static string Calistir(string kok) {
    var hepsi = new List<V>(); var hapAN = new double[29]; int trna = 0, pass = 0;
    foreach (var l in File.ReadAllLines(kok + @"\veri\gnomad_chrM.vcf")) {
      if (l.Length == 0 || l[0] == '#') continue; var c = l.Split('\t');
      string inf = c[7]; string mt = Al(inf, "mitotip_trna_prediction"); if (mt == null) continue; trna++;
      if (c[6] != "PASS") continue; pass++;
      var v = new V { pos = int.Parse(c[1], ic), rf = c[3], alt = c[4], mitotip = mt, pon = Al(inf, "pon_mt_trna_prediction"),
                      hapTanim = Regex.IsMatch(inf, "(?:^|;)hap_defining_variant(?:;|=|$)"), kuresel = D(Al(inf, "AF_hom")) };
      var vep = (Al(inf, "vep") ?? "").Split('|'); v.gen = vep.Length > 3 ? vep[3] : "?";
      var af = (Al(inf, "hap_AF_hom") ?? "").Split('|'); var an = (Al(inf, "hap_AN") ?? "").Split('|');
      if (af.Length != 29 || an.Length != 29) continue;
      for (int i = 0; i < 29; i++) { v.af[i] = D(af[i]); hapAN[i] = Math.Max(hapAN[i], D(an[i])); }
      v.enBuyukAf = v.af.Max(); hepsi.Add(v);
    }
    P("tRNA varyanti: {0}; FILTER=PASS olan: {1}; okunan: {2}", trna, pass, hepsi.Count);
    P("Haplogrup orneklem buyuklugu (hap_AN): {0}", string.Join("  ", Enumerable.Range(0, 29).Select(i => H[i] + "=" + hapAN[i].ToString("F0", ic))));
    P("Kural 4 geregi disarida birakilanlar (hap_AN<500): {0}", string.Join(", ", Enumerable.Range(0, 29).Where(i => hapAN[i] < 500).Select(i => H[i] + "(" + hapAN[i].ToString("F0", ic) + ")")));
    P("MitoTIP siniflari: {0}", string.Join("  ", hepsi.GroupBy(v => v.mitotip).OrderByDescending(g => g.Count()).Select(g => g.Key + "=" + g.Count())));
    P("PON siniflari: {0}", string.Join("  ", hepsi.GroupBy(v => v.pon).OrderByDescending(g => g.Count()).Select(g => g.Key + "=" + g.Count())));

    var araclar = new[] {
      new { ad = "MitoTIP genis", f = (Func<V,bool>)(v => v.mitotip == "possibly_pathogenic" || v.mitotip == "likely_pathogenic") },
      new { ad = "MitoTIP dar  ", f = (Func<V,bool>)(v => v.mitotip == "likely_pathogenic") },
      new { ad = "PON genis    ", f = (Func<V,bool>)(v => v.pon == "likely_pathogenic" || v.pon == "pathogenic") },
      new { ad = "PON dar      ", f = (Func<V,bool>)(v => v.pon == "pathogenic") } };
    var esikler = new[] { 0.001, 0.01, 0.05 };
    int[] iA = Idx(AFR, hapAN), iE = Idx(AVR, hapAN), iS = Idx(ASY, hapAN);
    P("\nKumeler: Afrika={0} | Avrupa={1} | Asya-Amerika={2}", string.Join(",", iA.Select(i => H[i])), string.Join(",", iE.Select(i => H[i])), string.Join(",", iS.Select(i => H[i])));

    foreach (var esik in esikler) {
      var B = hepsi.Where(v => v.enBuyukAf >= esik).ToList();
      P("\n================ Esik: haplogrup ici en buyuk siklik >= {0} ; kume B = {1} varyant ({2} haplogrup tanimlayici)", esik, B.Count, B.Count(v => v.hapTanim));
      if (B.Count < 15) { P("  varyant sayisi az, atlandi"); continue; }
      foreach (var a in araclar) {
        P("  -- {0}: B icinde isaretlenen {1}/{2}", a.ad, B.Count(a.f), B.Count);
        var sat = new List<string>();
        foreach (int i in Enumerable.Range(0, 29).Where(i => hapAN[i] >= 500)) {
          double y, ya, yu, r, ra, ru; Boot(B, a.f, i, out y, out ya, out yu, false); Boot(B, a.f, i, out r, out ra, out ru, true);
          sat.Add(string.Format(ic, "     {0,-3} AN={1,-6} yuk={2:F3} [{3:F3}; {4:F3}]  oran={5:P1} [{6:P1}; {7:P1}]", H[i], hapAN[i].ToString("F0", ic), y, ya, yu, r, ra, ru));
        }
        foreach (var s in sat) P(s);
        foreach (var k in new[] { new { n = "Afrika - Avrupa", a1 = iA, a2 = iE }, new { n = "Asya   - Avrupa", a1 = iS, a2 = iE }, new { n = "Afrika - Asya  ", a1 = iA, a2 = iS } }) {
          double f1, l1, u1, f2, l2, u2;
          BootFark(B, a.f, k.a1, k.a2, false, out f1, out l1, out u1); BootFark(B, a.f, k.a1, k.a2, true, out f2, out l2, out u2);
          P("     FARK {0}: yuk {1:F3} [{2:F3}; {3:F3}] | oran {4:P1} [{5:P1}; {6:P1}]", k.n, f1, l1, u1, f2, l2, u2);
        }
        var B2 = B.Where(v => !v.hapTanim).ToList();
        if (B2.Count >= 15) { double f3, l3, u3; BootFark(B2, a.f, iA, iE, false, out f3, out l3, out u3);
          P("     DENETIM haplogrup tanimlayicilar cikarilinca (n={0}): Afrika-Avrupa yuk farki {1:F3} [{2:F3}; {3:F3}]", B2.Count, f3, l3, u3); }
      }
    }
    File.WriteAllText(kok + @"\sonuclar\haplogrup_sonuc.txt", o.ToString(), Encoding.UTF8); return o.ToString();
  }
}
