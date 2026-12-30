// Kural 3: bagimsiz kohortta (HelixMTdb, 196.554 kisi) yineleniyor mu?
// Helix haplogrup paydasi vermiyor; bu yuzden paydasiz olcu kullanilir:
//   Oran(h) = toplam_v sayim_hom(v,h)*I(isaret) / toplam_v sayim_hom(v,h)
// Zararsiz kume B gnomAD'den alinir (ayni varyantlar), tahminler gnomAD VCF'inden eslestirilir.
// Ayrica farki tasiyan varyantlar listelenir.
using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
using System.Text.RegularExpressions;
public static class HelixYin {
  static CultureInfo ic = CultureInfo.InvariantCulture; static StringBuilder o = new StringBuilder(); static Random rnd = new Random(20261229);
  static void P(string s, params object[] a) { o.AppendLine(string.Format(ic, s, a)); }
  static readonly string[] H = "A B C D E F G H HV I J K L0 L1 L2 L3 L4 L5 M N P R T U V W X Y Z".Split(' ');
  static readonly HashSet<string> AFR = new HashSet<string>("L0 L1 L2 L3 L4 L5".Split(' '));
  static readonly HashSet<string> AVR = new HashSet<string>("H HV I J K T U V W X".Split(' '));
  static readonly HashSet<string> ASY = new HashSet<string>("A B C D E F G M N P R Y Z".Split(' '));
  class G { public string mitotip, pon, gen; public bool hapTanim; public double[] af = new double[29]; public double enBuyuk; }
  class Hx { public string anahtar, gen; public Dictionary<string,double> hap = new Dictionary<string,double>(); }
  static string Al(string s, string k) { var m = Regex.Match(s, "(?:^|;)" + k + "=([^;]*)"); return m.Success ? m.Groups[1].Value : null; }
  static double D(string s) { double v; return double.TryParse(s, NumberStyles.Float, ic, out v) ? v : 0; }

  public static string Calistir(string kok) {
    // --- gnomAD: tahminler + zararsiz kume
    var gn = new Dictionary<string,G>();
    foreach (var l in File.ReadAllLines(kok + @"\veri\gnomad_chrM.vcf")) {
      if (l.Length == 0 || l[0] == '#') continue; var c = l.Split('\t'); if (c[6] != "PASS") continue;
      string inf = c[7]; string mt = Al(inf, "mitotip_trna_prediction"); if (mt == null) continue;
      var af = (Al(inf, "hap_AF_hom") ?? "").Split('|'); if (af.Length != 29) continue;
      var g = new G { mitotip = mt, pon = Al(inf, "pon_mt_trna_prediction"), hapTanim = Regex.IsMatch(inf, "(?:^|;)hap_defining_variant(?:;|=|$)") };
      var vep = (Al(inf, "vep") ?? "").Split('|'); g.gen = vep.Length > 3 ? vep[3] : "?";
      for (int i = 0; i < 29; i++) g.af[i] = D(af[i]); g.enBuyuk = g.af.Max();
      gn[c[1] + ":" + c[3] + ">" + c[4]] = g;
    }
    // --- Helix
    var hx = new List<Hx>(); int satir = 0, eslesen = 0;
    foreach (var l in File.ReadAllLines(kok + @"\veri\helixmtdb.tsv").Skip(1)) {
      var c = l.Split('\t'); if (c.Length < 12) continue; satir++;
      var al = Regex.Matches(c[1], "\"([^\"]+)\"");  if (al.Count < 2) continue;
      string anah = c[0].Replace("chrM:", "") + ":" + al[0].Groups[1].Value + ">" + al[1].Groups[1].Value;
      if (!gn.ContainsKey(anah)) continue; eslesen++;
      var h = new Hx { anahtar = anah, gen = c[3] };
      foreach (Match m in Regex.Matches(c[10], "\\[\"([^\"]+)\",(\\d+)\\]")) { string k = m.Groups[1].Value; double v = D(m.Groups[2].Value); if (h.hap.ContainsKey(k)) h.hap[k] += v; else h.hap[k] = v; }
      hx.Add(h);
    }
    P("Helix satiri: {0}; gnomAD tRNA tahmini ile eslesen: {1}", satir, eslesen);
    P("Helix'te gorulen haplogrup etiketleri: {0}", string.Join(" ", hx.SelectMany(q => q.hap.Keys).Distinct().OrderBy(q => q)));

    var araclar = new[] {
      new { ad = "MitoTIP genis", f = (Func<G,bool>)(g => g.mitotip == "possibly_pathogenic" || g.mitotip == "likely_pathogenic") },
      new { ad = "PON genis    ", f = (Func<G,bool>)(g => g.pon == "likely_pathogenic" || g.pon == "pathogenic") } };

    foreach (var esik in new[] { 0.001, 0.01 }) {
      var B = hx.Where(q => gn[q.anahtar].enBuyuk >= esik).ToList();
      P("\n======== Esik {0}: Helix'te eslesen zararsiz varyant = {1}", esik, B.Count);
      foreach (var a in araclar) {
        P("  -- {0} (isaretli {1}/{2})", a.ad, B.Count(q => a.f(gn[q.anahtar])), B.Count);
        Func<IList<Hx>,string,double> oran = (k, hh) => { double x = 0, y = 0; foreach (var q in k) { double n; if (!q.hap.TryGetValue(hh, out n)) continue; y += n; if (a.f(gn[q.anahtar])) x += n; } return y > 0 ? x / y : double.NaN; };
        var etk = hx.SelectMany(q => q.hap.Keys).Distinct().Where(hh => B.Sum(q => q.hap.ContainsKey(hh) ? q.hap[hh] : 0) >= 200).OrderBy(q => q).ToList();
        foreach (var hh in etk) {
          double v = oran(B, hh); var bs = new List<double>();
          for (int i = 0; i < 1000; i++) { var k = new Hx[B.Count]; for (int j = 0; j < B.Count; j++) k[j] = B[rnd.Next(B.Count)]; double z = oran(k, hh); if (!double.IsNaN(z)) bs.Add(z); }
          bs.Sort(); double toplam = B.Sum(q => q.hap.ContainsKey(hh) ? q.hap[hh] : 0);
          P("     {0,-3} gozlem={1,-7} oran={2:P1} [{3:P1}; {4:P1}]", hh, toplam.ToString("F0", ic), v, bs.Count > 40 ? bs[(int)(bs.Count * .025)] : double.NaN, bs.Count > 40 ? bs[(int)(bs.Count * .975)] : double.NaN);
        }
        Func<IList<Hx>,HashSet<string>,double> kume = (k, s) => { var hs = etk.Where(s.Contains).ToList(); if (hs.Count == 0) return double.NaN; return hs.Average(hh => { double z = oran(k, hh); return double.IsNaN(z) ? 0 : z; }); };
        foreach (var p in new[] { new { n = "Afrika - Avrupa", s1 = AFR, s2 = AVR }, new { n = "Asya   - Avrupa", s1 = ASY, s2 = AVR } }) {
          double f = kume(B, p.s1) - kume(B, p.s2); var bs = new List<double>();
          for (int i = 0; i < 1000; i++) { var k = new Hx[B.Count]; for (int j = 0; j < B.Count; j++) k[j] = B[rnd.Next(B.Count)]; bs.Add(kume(k, p.s1) - kume(k, p.s2)); }
          bs.Sort(); P("     FARK {0}: {1:P1} [{2:P1}; {3:P1}]", p.n, f, bs[25], bs[974]);
        }
        var B2 = B.Where(q => !gn[q.anahtar].hapTanim).ToList();
        if (B2.Count > 10) { double f2 = kume(B2, AFR) - kume(B2, AVR); P("     DENETIM haplogrup tanimlayicilar cikarilinca (n={0}): Afrika-Avrupa {1:P1}", B2.Count, f2); }
      }
    }
    // --- farki tasiyan varyantlar (gnomAD)
    P("\n======== Afrika yukunu tasiyan varyantlar (gnomAD, PON genis, esik 0.001)");
    int[] iA = Enumerable.Range(0, 29).Where(i => AFR.Contains(H[i])).ToArray();
    var tasiyan = gn.Where(kv => kv.Value.enBuyuk >= 0.001 && (kv.Value.pon == "likely_pathogenic" || kv.Value.pon == "pathogenic"))
                    .Select(kv => new { k = kv.Key, g = kv.Value, afr = iA.Sum(i => kv.Value.af[i]) })
                    .OrderByDescending(q => q.afr).Take(10).ToList();
    foreach (var t in tasiyan) P("   m.{0,-14} {1,-7} MitoTIP={2,-20} PON={3,-18} hapTanim={4,-5} Afrika-AF toplam={5:F3}  en yuksek haplogrup={6}",
      t.k, t.g.gen, t.g.mitotip, t.g.pon, t.g.hapTanim, t.afr, H[Array.IndexOf(t.g.af, t.g.af.Max())]);
    P("\n   Afrika yukunun en buyuk tek varyanttan gelen payi: {0:P0}", tasiyan.Count > 0 ? tasiyan[0].afr / tasiyan.Sum(q => q.afr) : 0);
    File.WriteAllText(kok + @"\sonuclar\helix_yineleme.txt", o.ToString(), Encoding.UTF8); return o.ToString();
  }
}
