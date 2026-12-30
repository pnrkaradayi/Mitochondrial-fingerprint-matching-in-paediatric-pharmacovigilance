// Mitokondriyal parmak izi, 3. surum: VAKA ICI BIRLIKTE-GORULME (cift terim) oznitelikleri.
//
// Gerekce: v2 marjinaldir. "Laktat" ve "isitme kaybi" ayri koordinatlardir; ilac duzeyinde
// ikisinin de yuksek olmasi, bunlarin AYNI hastada gorulmesi anlamina gelmez. Mitokondriyal
// toksin sendromu ayni cocukta uretir; yogun bakim ilaci ise farkli cocuklarda. Marjinal
// istatistik bu ikisini ayirt edemez, vaka ici birlikte-gorulme edebilir.
//
// Oznitelikler: 35 tekil IC  +  destegi yeterli terim ciftlerinin IC'leri.
//   a_{d,(t,u)} = ilac d'yi VE t ile u'yu birlikte iceren bildirim sayisi
//   E_{d,(t,u)} = n_d * n_{(t,u)} / N
//   x = log2((a+0.5)/(E+0.5)),  sonra ilaclar arasinda z-puani
//
// ON KAYIT (FAERS_ON_KAYIT.md, Ek Taahhut 30 Aralik 2026) geregi DEGISMEYENLER:
//   referans liste, leave-one-out, Mann-Whitney AUC, lambda = 0.05, 3000 tur, >= 80 vaka.
//   Cift secimi yalnizca veri destegine gore (n_{(t,u)} >= 30); etiket kullanilmaz.
// Sonuc 0.759'un altina duserse aynen raporlanacak; parametre yeniden denenmeyecek.
using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class ParmakIzi3 {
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
  const int ENAZ_CIFT = 30;              // on kayitta sabitlendi
  class D { public string ad; public int vaka; public double[] x; public bool refMi; public double tek, v2, v3; }

  static double AUC(IEnumerable<D> hepsi, Func<D,double> f, Func<D,bool> poz) {
    var p = hepsi.Where(poz).Select(f).ToList(); var n = hepsi.Where(d => !poz(d)).Select(f).ToList();
    if (p.Count == 0 || n.Count == 0) return double.NaN;
    double s = 0; foreach (var a in p) foreach (var b in n) s += a > b ? 1 : (a == b ? 0.5 : 0);
    return s / (p.Count * (double)n.Count);
  }
  static double[] Ridge(List<D> egitim, int bas, int F, double lambda, int tur) {
    var w = new double[F + 1]; double hiz = 0.5; int n = egitim.Count;
    double poz = egitim.Count(d => d.refMi); double agirlikPoz = (n - poz) / Math.Max(poz, 1);
    for (int t = 0; t < tur; t++) {
      var g = new double[F + 1];
      foreach (var d in egitim) {
        double z = w[F]; for (int j = 0; j < F; j++) z += w[j] * d.x[bas + j];
        double p = 1.0 / (1.0 + Math.Exp(-Math.Max(-30, Math.Min(30, z))));
        double y = d.refMi ? 1 : 0; double a = d.refMi ? agirlikPoz : 1.0;
        double e = a * (p - y);
        for (int j = 0; j < F; j++) g[j] += e * d.x[bas + j]; g[F] += e;
      }
      for (int j = 0; j < F; j++) w[j] = w[j] - hiz * (g[j] / n + lambda * w[j]);
      w[F] = w[F] - hiz * (g[F] / n);
    }
    return w;
  }
  static double Puan(double[] w, D d, int bas, int F) {
    double z = w[F]; for (int j = 0; j < F; j++) z += w[j] * d.x[bas + j]; return z; }

  static void LOO(List<D> hepsi, int bas, int F, double lambda, int tur, Action<D,double> yaz) {
    foreach (var d in hepsi) {
      var egitim = d.refMi ? hepsi.Where(x => x.ad != d.ad).ToList() : hepsi;
      var w = Ridge(egitim, bas, F, lambda, tur);
      yaz(d, Puan(w, d, bas, F));
    }
  }

  public static string Calistir(string kok, string temiz) {
    var basla = DateTime.Now;
    // ---- veri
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

    int T = PANEL.Length;
    var yer = new Dictionary<string,int>(); for (int i = 0; i < T; i++) yer[PANEL[i]] = i;
    var terimVaka = new HashSet<string>[T]; for (int i = 0; i < T; i++) terimVaka[i] = new HashSet<string>();
    // vaka basina panel terimleri + cift sayimi
    var ciftVaka = new Dictionary<long, HashSet<string>>();
    foreach (var kv in vakaPT) {
      var idx = new List<int>();
      foreach (var pt in kv.Value) { int k; if (yer.TryGetValue(pt, out k)) { terimVaka[k].Add(kv.Key); if (!idx.Contains(k)) idx.Add(k); } }
      idx.Sort();
      for (int a = 0; a < idx.Count; a++) for (int b = a + 1; b < idx.Count; b++) {
        long key = (long)idx[a] * 1000 + idx[b];
        HashSet<string> s; if (!ciftVaka.TryGetValue(key, out s)) { s = new HashSet<string>(); ciftVaka[key] = s; } s.Add(kv.Key); } }
    var terimN = new int[T]; for (int i = 0; i < T; i++) terimN[i] = terimVaka[i].Count;
    var ciftler = ciftVaka.Where(z => z.Value.Count >= ENAZ_CIFT).OrderByDescending(z => z.Value.Count).ToList();
    int K = ciftler.Count;
    P("Vaka ici birlikte-gorulme: {0} olasi ciftin {1} tanesi >= {2} bildirim destegine sahip.", T*(T-1)/2, K, ENAZ_CIFT);
    P("En cok birlikte gorulen 12 cift:");
    foreach (var z in ciftler.Take(12))
      P("    {0,-34} x {1,-34} {2,6}", PANEL[(int)(z.Key/1000)], PANEL[(int)(z.Key%1000)], z.Value.Count);

    var ilacVaka = new Dictionary<string, List<string>>();
    foreach (var kv in vakaIlac) foreach (var il in kv.Value) {
      List<string> q; if (!ilacVaka.TryGetValue(il, out q)) { q = new List<string>(); ilacVaka[il] = q; } q.Add(kv.Key); }

    // ---- oznitelikler: [0..T) tekil, [T..T+K) cift
    int F = T + K; var hepsi = new List<D>();
    foreach (var kv in ilacVaka) { if (kv.Value.Count < ENAZ_VAKA) continue;
      var d = new D { ad = kv.Key, vaka = kv.Value.Count, x = new double[F] };
      d.refMi = REF.Any(r => kv.Key.Contains(r));
      var kume = new HashSet<string>(kv.Value);
      for (int i = 0; i < T; i++) { double a = 0; foreach (var r in terimVaka[i]) if (kume.Contains(r)) a++;
        double bek = (double)d.vaka * terimN[i] / N; d.x[i] = Math.Log((a + 0.5) / (bek + 0.5), 2); }
      for (int j = 0; j < K; j++) { double a = 0; foreach (var r in ciftler[j].Value) if (kume.Contains(r)) a++;
        double bek = (double)d.vaka * ciftler[j].Value.Count / N; d.x[T + j] = Math.Log((a + 0.5) / (bek + 0.5), 2); }
      d.tek = d.x[0]; hepsi.Add(d); }
    for (int i = 0; i < F; i++) { double m = hepsi.Average(d => d.x[i]);
      double sd = Math.Sqrt(hepsi.Average(d => (d.x[i] - m) * (d.x[i] - m))); if (sd < 1e-9) sd = 1;
      foreach (var d in hepsi) d.x[i] = (d.x[i] - m) / sd; }
    var refler = hepsi.Where(d => d.refMi).ToList();
    P("\nilac={0} (>= {1} vaka); referans toksin={2}; oznitelik: {3} tekil + {4} cift = {5}",
      hepsi.Count, ENAZ_VAKA, refler.Count, T, K, F);
    P("veri hazirligi: {0:F0} sn", (DateTime.Now - basla).TotalSeconds);

    double lambda = 0.05; int tur = 3000;
    var t1 = DateTime.Now;
    LOO(hepsi, 0, T, lambda, tur, (d, s) => d.v2 = s);          // v2: yalniz tekil
    P("v2 LOO: {0:F0} sn", (DateTime.Now - t1).TotalSeconds);
    var t2 = DateTime.Now;
    LOO(hepsi, 0, F, lambda, tur, (d, s) => d.v3 = s);          // v3: tekil + cift
    P("v3 LOO: {0:F0} sn", (DateTime.Now - t2).TotalSeconds);

    Func<D,bool> poz = d => d.refMi;
    double aTek = AUC(hepsi, d => d.tek, poz), a2 = AUC(hepsi, d => d.v2, poz), a3 = AUC(hepsi, d => d.v3, poz);
    P("\n  *** AUC (on kayit referans listesi, leave-one-out) ***");
    P("    klasik: yalniz 'Lactic acidosis' IC              : {0:F3}", aTek);
    P("    v2: tekil panel IC + ridge                       : {0:F3}", a2);
    P("    v3: tekil + VAKA ICI CIFT IC + ridge             : {0:F3}", a3);
    P("    v3 - v2 = {0:+0.000;-0.000}", a3 - a2);
    P("    ON KAYIT OLCUTU: v3 ana yontem olabilmesi icin v2'yi GECMELI.  -> {0}",
      a3 > a2 ? "GECTI" : "GECMEDI (v2 ana yontem kalir, v3 ikincil analiz olarak raporlanir)");

    var sTek = hepsi.OrderByDescending(d => d.tek).Select((d, i) => new { d.ad, r = i + 1 }).ToDictionary(x => x.ad, x => x.r);
    var s2 = hepsi.OrderByDescending(d => d.v2).Select((d, i) => new { d.ad, r = i + 1 }).ToDictionary(x => x.ad, x => x.r);
    var s3 = hepsi.OrderByDescending(d => d.v3).Select((d, i) => new { d.ad, r = i + 1 }).ToDictionary(x => x.ad, x => x.r);
    Func<Dictionary<string,int>,double> ort = s => refler.Select(d => (double)s[d.ad]).OrderBy(x => x).ElementAt(refler.Count / 2);
    P("    ortanca sira ({0} ilac): klasik {1:F0} | v2 {2:F0} | v3 {3:F0}", hepsi.Count, ort(sTek), ort(s2), ort(s3));
    P("    ilk 50:  klasik {0} | v2 {1} | v3 {2}", refler.Count(d => sTek[d.ad] <= 50), refler.Count(d => s2[d.ad] <= 50), refler.Count(d => s3[d.ad] <= 50));
    P("    ilk 100: klasik {0} | v2 {1} | v3 {2}", refler.Count(d => sTek[d.ad] <= 100), refler.Count(d => s2[d.ad] <= 100), refler.Count(d => s3[d.ad] <= 100));

    // ---- tam model agirliklari
    var wTam = Ridge(hepsi, 0, F, lambda, tur);
    P("\n  en agirlikli CIFT oznitelikler (sendromik imza):");
    var ciftSira = Enumerable.Range(0, K).OrderByDescending(j => Math.Abs(wTam[T + j])).Take(14);
    foreach (var j in ciftSira)
      P("    {0,-30} x {1,-30} {2:+0.000;-0.000}", PANEL[(int)(ciftler[j].Key/1000)], PANEL[(int)(ciftler[j].Key%1000)], wTam[T + j]);
    P("\n  en agirlikli TEKIL terimler:");
    foreach (var i in Enumerable.Range(0, T).OrderByDescending(i => Math.Abs(wTam[i])).Take(10))
      P("    {0,-40} {1:+0.000;-0.000}", PANEL[i], wTam[i]);

    P("\n  v3 puani en yuksek, referans listesinde OLMAYAN ilaclar:");
    P("    {0,-34} {1,-7} {2,-8} {3,-8} {4}", "ILAC", "vaka", "v3", "v2", "v2 sira -> v3 sira");
    foreach (var d in hepsi.Where(x => !x.refMi).OrderByDescending(x => x.v3).Take(25))
      P("    {0,-34} {1,-7} {2,-8:F2} {3,-8:F2} {4} -> {5}", d.ad.Length > 33 ? d.ad.Substring(0,33) : d.ad, d.vaka, d.v3, d.v2, s2[d.ad], s3[d.ad]);

    // ---- cikti dosyalari
    var tsv = new StringBuilder("ilac\tvaka\treferans\tklasik\tv2\tv3\n");
    foreach (var d in hepsi) tsv.AppendFormat(ic, "{0}\t{1}\t{2}\t{3:F6}\t{4:F6}\t{5:F6}\n", d.ad, d.vaka, d.refMi ? 1 : 0, d.tek, d.v2, d.v3);
    File.WriteAllText(kok + @"\sonuclar\benchmark_veri_v3.tsv", tsv.ToString(), Encoding.UTF8);
    var ag = new StringBuilder("tur\tterim1\tterim2\tagirlik\n");
    for (int i = 0; i < T; i++) ag.AppendFormat(ic, "tekil\t{0}\t\t{1:F6}\n", PANEL[i], wTam[i]);
    for (int j = 0; j < K; j++) ag.AppendFormat(ic, "cift\t{0}\t{1}\t{2:F6}\n", PANEL[(int)(ciftler[j].Key/1000)], PANEL[(int)(ciftler[j].Key%1000)], wTam[T + j]);
    File.WriteAllText(kok + @"\sonuclar\benchmark_agirlik_v3.tsv", ag.ToString(), Encoding.UTF8);
    P("\ntoplam sure: {0:F0} sn", (DateTime.Now - basla).TotalSeconds);
    File.WriteAllText(kok + @"\sonuclar\parmak_izi_v3.txt", o.ToString(), Encoding.UTF8);
    return o.ToString();
  }
}
