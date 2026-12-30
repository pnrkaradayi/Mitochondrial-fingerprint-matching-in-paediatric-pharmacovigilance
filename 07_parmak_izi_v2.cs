// Mitokondriyal parmak izi, 2. surum.
//
// 1. SURUM BASARISIZ OLDU (kayit icin): panel IC vektorlerinin bilinen toksin merkezine KOSINUS
// benzerligi, AUC 0,524 verdi; klasik tek terimli yontem 0,619. Neden: IC vektorleri seyrek ve
// yumusatilmis oldugu icin az bildirimli ilaclarin hepsi ayni "bos" yone bakiyor ve kosinus 0,82
// civarinda sabitleniyor. Kosinus, kanit gucunu hic hesaba katmiyor.
//
// 2. SURUM: denetimli, cezali (ridge) lojistik regresyon.
//   - Oznitelik: panel terimlerinin IC degerleri, ilaclar arasinda z-puanina cevrilmis
//     (boylece her terim esit agirlikta baslar; nadir terim sirf nadir diye bastirilmaz).
//   - Bildirim sayisi oznitelik DEGIL: referans toksinler eski ve cok bildirilmis ilaclar oldugu
//     icin model "cok bildirilen = toksin" kestirmesini ogrenmemeli.
//   - DEGERLENDIRME DEGISMEDI: ayni on kayit referans listesi, ayni leave-one-out, ayni AUC.
//     Yontem gelistirildi, olcut degil.
using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class ParmakIzi2 {
  static CultureInfo ic = CultureInfo.InvariantCulture; static StringBuilder o = new StringBuilder();
  static void P(string s, params object[] a) { o.AppendLine(string.Format(ic, s, a)); }
  static readonly string[] PANEL = {
    "Lactic acidosis","Hyperlactacidaemia","Blood lactic acid increased","Mitochondrial toxicity","Mitochondrial cytopathy",
    "Mitochondrial myopathy","Mitochondrial encephalomyopathy","Mitochondrial enzyme deficiency","Mitochondrial DNA mutation",
    "Hepatic steatosis","Steatohepatitis","Hepatic failure","Hepatotoxicity","Rhabdomyolysis","Myopathy","Myopathy toxic",
    "Myoglobinuria","Blood creatine phosphokinase increased","Optic neuropathy","Optic atrophy","Neuropathy peripheral",
    "Polyneuropathy","Deafness neurosensory","Ototoxicity","Hypoacusis","Fanconi syndrome","Fanconi syndrome acquired",
    "Renal tubular acidosis","Lipoatrophy","Lipodystrophy acquired","Cardiomyopathy","Pancreatitis acute","Muscular weakness",
    "Hypoglycaemia","Seizure" };
  static readonly string[] REF = { "ZIDOVUDINE","STAVUDINE","DIDANOSINE","LAMIVUDINE","ABACAVIR","EMTRICITABINE","TENOFOVIR",
    "ENTECAVIR","ADEFOVIR","VALPROIC","VALPROATE","DIVALPROEX","LINEZOLID","GENTAMICIN","AMIKACIN","TOBRAMYCIN","STREPTOMYCIN",
    "NEOMYCIN","PROPOFOL","METFORMIN","SALICYL","ASPIRIN","DOXORUBICIN","DAUNORUBICIN","IDARUBICIN","EPIRUBICIN","CISPLATIN",
    "CARBOPLATIN","AMIODARONE","DOXYCYCLINE","TIGECYCLINE","MINOCYCLINE","CIPROFLOXACIN","LEVOFLOXACIN","MOXIFLOXACIN",
    "SIMVASTATIN","ATORVASTATIN","PARACETAMOL","ACETAMINOPHEN","CHLORAMPHENICOL","NITROFURANTOIN" };
  const int ENAZ_VAKA = 80;
  class D { public string ad; public int vaka; public double[] x; public bool refMi; public double tek, kos, ridge; }

  static double AUC(IEnumerable<D> hepsi, Func<D,double> f, Func<D,bool> poz) {
    var p = hepsi.Where(poz).Select(f).ToList(); var n = hepsi.Where(d => !poz(d)).Select(f).ToList();
    if (p.Count == 0 || n.Count == 0) return double.NaN;
    double s = 0; foreach (var a in p) foreach (var b in n) s += a > b ? 1 : (a == b ? 0.5 : 0);
    return s / (p.Count * (double)n.Count);
  }
  // cezali lojistik regresyon, toplu gradyan inisi
  static double[] Ridge(List<D> egitim, Func<D,double> etiket, int F, double lambda, int tur) {
    var w = new double[F + 1]; double hiz = 0.5; int n = egitim.Count;
    double poz = egitim.Count(d => etiket(d) > 0.5); double agirlikPoz = (n - poz) / Math.Max(poz, 1); // dengesizlik duzeltmesi
    for (int t = 0; t < tur; t++) {
      var g = new double[F + 1];
      foreach (var d in egitim) {
        double z = w[F]; for (int j = 0; j < F; j++) z += w[j] * d.x[j];
        double p = 1.0 / (1.0 + Math.Exp(-Math.Max(-30, Math.Min(30, z))));
        double y = etiket(d); double a = y > 0.5 ? agirlikPoz : 1.0;
        double e = a * (p - y);
        for (int j = 0; j < F; j++) g[j] += e * d.x[j]; g[F] += e;
      }
      for (int j = 0; j < F; j++) w[j] = w[j] - hiz * (g[j] / n + lambda * w[j]);
      w[F] = w[F] - hiz * (g[F] / n);
    }
    return w;
  }
  static double Puan(double[] w, D d, int F) { double z = w[F]; for (int j = 0; j < F; j++) z += w[j] * d.x[j]; return z; }

  public static string Calistir(string kok, string temiz, string etiket) {
    var vakaPT = new Dictionary<string, List<string>>();
    foreach (var l in File.ReadLines(temiz + @"\reaksiyon.tsv").Skip(1)) {
      int i = l.IndexOf('\t'); if (i < 0) continue; string id = l.Substring(0, i), pt = l.Substring(i + 1);
      List<string> q; if (!vakaPT.TryGetValue(id, out q)) { q = new List<string>(); vakaPT[id] = q; } q.Add(pt); }
    var vakaIlac = new Dictionary<string, HashSet<string>>();
    foreach (var l in File.ReadLines(temiz + @"\ilac.tsv").Skip(1)) {
      var c = l.Split('\t'); if (c.Length < 5) continue; if (c[2] != "PS" && c[2] != "SS") continue;
      string et = (string.IsNullOrWhiteSpace(c[4]) ? c[3] : c[4]).Trim().TrimEnd('.').ToUpperInvariant();
      if (et.Length < 3) continue;
      HashSet<string> q; if (!vakaIlac.TryGetValue(c[0], out q)) { q = new HashSet<string>(); vakaIlac[c[0]] = q; } q.Add(et); }
    int N = File.ReadLines(temiz + @"\vaka.tsv").Skip(1).Count();

    var terimVaka = new Dictionary<string, HashSet<string>>();
    foreach (var t in PANEL) terimVaka[t] = new HashSet<string>();
    foreach (var kv in vakaPT) foreach (var pt in kv.Value) { HashSet<string> s; if (terimVaka.TryGetValue(pt, out s)) s.Add(kv.Key); }
    var terimN = PANEL.Select(t => terimVaka[t].Count).ToArray();

    var ilacVaka = new Dictionary<string, List<string>>();
    foreach (var kv in vakaIlac) foreach (var il in kv.Value) {
      List<string> q; if (!ilacVaka.TryGetValue(il, out q)) { q = new List<string>(); ilacVaka[il] = q; } q.Add(kv.Key); }

    int F = PANEL.Length; var hepsi = new List<D>();
    foreach (var kv in ilacVaka) { if (kv.Value.Count < ENAZ_VAKA) continue;
      var d = new D { ad = kv.Key, vaka = kv.Value.Count, x = new double[F] };
      d.refMi = REF.Any(r => kv.Key.Contains(r)); var kume = new HashSet<string>(kv.Value);
      for (int i = 0; i < F; i++) { double a = kume.Count(x => terimVaka[PANEL[i]].Contains(x));
        double bek = (double)d.vaka * terimN[i] / N; d.x[i] = Math.Log((a + 0.5) / (bek + 0.5), 2); }
      d.tek = d.x[0]; hepsi.Add(d); }
    // z-puani
    for (int i = 0; i < F; i++) { double m = hepsi.Average(d => d.x[i]);
      double sd = Math.Sqrt(hepsi.Average(d => (d.x[i] - m) * (d.x[i] - m))); if (sd < 1e-9) sd = 1;
      foreach (var d in hepsi) d.x[i] = (d.x[i] - m) / sd; }
    var refler = hepsi.Where(d => d.refMi).ToList();
    P("[{0}] ilac={1} (>= {2} vaka); referans toksin={3}; oznitelik={4}", etiket, hepsi.Count, ENAZ_VAKA, refler.Count, F);

    // --- 1. surum (kosinus) yeniden, karsilastirma icin
    foreach (var d in hepsi) { var kul = refler.Where(r => r.ad != d.ad).ToList();
      var mk = new double[F]; foreach (var r in kul) for (int i = 0; i < F; i++) mk[i] += r.x[i] / kul.Count;
      double a1 = 0, b1 = 0, c1 = 0; for (int i = 0; i < F; i++) { a1 += d.x[i]*mk[i]; b1 += d.x[i]*d.x[i]; c1 += mk[i]*mk[i]; }
      d.kos = (b1 <= 0 || c1 <= 0) ? 0 : a1 / Math.Sqrt(b1 * c1); }

    // --- 2. surum: ridge lojistik, LEAVE-ONE-OUT
    double lambda = 0.05; int tur = 3000;
    foreach (var d in hepsi) {
      var egitim = d.refMi ? hepsi.Where(x => x.ad != d.ad).ToList() : hepsi;
      var w = Ridge(egitim, x => x.refMi ? 1 : 0, F, lambda, tur);
      d.ridge = Puan(w, d, F);
    }
    Func<D,bool> poz = d => d.refMi;
    double aTek = AUC(hepsi, d => d.tek, poz), aKos = AUC(hepsi, d => d.kos, poz), aRid = AUC(hepsi, d => d.ridge, poz);
    P("\n  *** AUC (on kayit referans toksinlerini geri bulma; leave-one-out) ***");
    P("    Klasik: yalniz 'Lactic acidosis' IC            : {0:F3}", aTek);
    P("    1. surum: panel kosinus benzerligi             : {0:F3}   <-- BASARISIZ", aKos);
    P("    2. surum: cezali lojistik (parmak izi)         : {0:F3}", aRid);
    P("    kazanc (2. surum - klasik) = {0:+0.000;-0.000}", aRid - aTek);

    var sTek = hepsi.OrderByDescending(d => d.tek).Select((d, i) => new { d.ad, r = i + 1 }).ToDictionary(x => x.ad, x => x.r);
    var sRid = hepsi.OrderByDescending(d => d.ridge).Select((d, i) => new { d.ad, r = i + 1 }).ToDictionary(x => x.ad, x => x.r);
    P("    referans toksinlerin ORTANCA sirasi ({0} ilac icinde): klasik {1:F0}, parmak izi {2:F0}", hepsi.Count,
      refler.Select(d => (double)sTek[d.ad]).OrderBy(x => x).ElementAt(refler.Count / 2),
      refler.Select(d => (double)sRid[d.ad]).OrderBy(x => x).ElementAt(refler.Count / 2));
    P("    ilk 50'ye giren referans: klasik {0}, parmak izi {1}", refler.Count(d => sTek[d.ad] <= 50), refler.Count(d => sRid[d.ad] <= 50));
    P("    ilk 100'e giren referans: klasik {0}, parmak izi {1}", refler.Count(d => sTek[d.ad] <= 100), refler.Count(d => sRid[d.ad] <= 100));

    // --- modelin ogrendigi agirliklar (tum referanslarla)
    var wTam = Ridge(hepsi, x => x.refMi ? 1 : 0, F, lambda, tur);
    P("\n  modelin en agirlikli terimleri (+ toksine isaret, - aleyhte):");
    foreach (var i in Enumerable.Range(0, F).OrderByDescending(i => Math.Abs(wTam[i])).Take(14))
      P("    {0,-40} {1:+0.000;-0.000}", PANEL[i], wTam[i]);

    P("\n  parmak izi en yuksek, referans listesinde OLMAYAN ilaclar:");
    P("    {0,-36} {1,-7} {2,-8} {3,-10} {4}", "ILAC", "vaka", "skor", "laktat z", "en guclu terimler");
    foreach (var d in hepsi.Where(x => !x.refMi).OrderByDescending(x => x.ridge).Take(30)) {
      var en = Enumerable.Range(0, F).OrderByDescending(i => d.x[i] * wTam[i]).Take(3).Where(i => d.x[i] > 0.8)
               .Select(i => PANEL[i] + string.Format(ic, "({0:F1})", d.x[i]));
      P("    {0,-36} {1,-7} {2,-8:F2} {3,-10:F2} {4}", d.ad.Length > 35 ? d.ad.Substring(0,35) : d.ad, d.vaka, d.ridge, d.x[0], string.Join(", ", en));
    }
    // sekiller icin ham puanlar
    var d2 = new StringBuilder("ilac\tvaka\treferans\tklasik\tparmakizi\n");
    foreach (var d in hepsi) d2.AppendFormat(ic, "{0}\t{1}\t{2}\t{3:F6}\t{4:F6}\n", d.ad, d.vaka, d.refMi ? 1 : 0, d.tek, d.ridge);
    File.WriteAllText(kok + @"\sonuclar\benchmark_veri.tsv", d2.ToString(), Encoding.UTF8);
    var d3 = new StringBuilder("terim\tagirlik\n");
    for (int i = 0; i < F; i++) d3.AppendFormat(ic, "{0}\t{1:F6}\n", PANEL[i], wTam[i]);
    File.WriteAllText(kok + @"\sonuclar\benchmark_agirlik.tsv", d3.ToString(), Encoding.UTF8);
    File.AppendAllText(kok + @"\sonuclar\parmak_izi_v2.txt", o.ToString(), Encoding.UTF8);
    return o.ToString();
  }
}
