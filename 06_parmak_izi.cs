// YONTEM: "mitokondriyal parmak izi esleştirmesi".
//
// Alandaki standart yontem (orantisizlik) her olayi TEK BASINA inceler: bir ilacin laktik asidoz
// RORu yuksekse sinyal denir. Sorun: laktik asidoz ozgul degildir; sok, sepsis, tumor yuku de yukseltir.
//
// Buradaki onerme: gercek bir mitokondriyal toksin TEK bir terimi degil, BUTUN BIR TERIM TAKIMINI
// birlikte yukseltir (laktat + miyopati/CK + hepatik steatoz + noropati + optik/isitme + renal tubuler).
// Yani ilacin yan etki PROFILI, bilinen mitokondriyal toksinlerin profiline benzer.
//
// Olcum: her ilac icin panel terimleri uzerinde IC (information component) vektoru; skor = bu vektorun,
// ONCEDEN YAZILMIS bilinen toksinlerin merkez vektorune kosinus benzerligi.
// Dogrulama: bilinen toksinler TEKER TEKER disarida birakilarak (leave-one-out) siralanir.
// Karsilastirma: ayni veride klasik tek terimli ROR siralamasi. Olcut: AUC (Mann-Whitney).
using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class ParmakIzi {
  static CultureInfo ic = CultureInfo.InvariantCulture; static StringBuilder o = new StringBuilder();
  static void P(string s, params object[] a) { o.AppendLine(string.Format(ic, s, a)); }

  // --- panel: on kayittaki Kademe 1 ve Kademe 2 terimleri (degistirilmedi)
  static readonly string[] PANEL = {
    "Lactic acidosis","Hyperlactacidaemia","Blood lactic acid increased","Mitochondrial toxicity","Mitochondrial cytopathy",
    "Mitochondrial myopathy","Mitochondrial encephalomyopathy","Mitochondrial enzyme deficiency","Mitochondrial DNA mutation",
    "Hepatic steatosis","Steatohepatitis","Hepatic failure","Hepatotoxicity","Rhabdomyolysis","Myopathy","Myopathy toxic",
    "Myoglobinuria","Blood creatine phosphokinase increased","Optic neuropathy","Optic atrophy","Neuropathy peripheral",
    "Polyneuropathy","Deafness neurosensory","Ototoxicity","Hypoacusis","Fanconi syndrome","Fanconi syndrome acquired",
    "Renal tubular acidosis","Lipoatrophy","Lipodystrophy acquired","Cardiomyopathy","Pancreatitis acute","Muscular weakness",
    "Hypoglycaemia","Seizure" };
  // --- referans: ON KAYITTAKI A listesi (bilinen, ders kitabi duzeyinde mitokondriyal toksinler)
  static readonly string[] REF = { "ZIDOVUDINE","STAVUDINE","DIDANOSINE","LAMIVUDINE","ABACAVIR","EMTRICITABINE","TENOFOVIR",
    "ENTECAVIR","ADEFOVIR","VALPROIC","VALPROATE","DIVALPROEX","LINEZOLID","GENTAMICIN","AMIKACIN","TOBRAMYCIN","STREPTOMYCIN",
    "NEOMYCIN","PROPOFOL","METFORMIN","SALICYL","ASPIRIN","DOXORUBICIN","DAUNORUBICIN","IDARUBICIN","EPIRUBICIN","CISPLATIN",
    "CARBOPLATIN","AMIODARONE","DOXYCYCLINE","TIGECYCLINE","MINOCYCLINE","CIPROFLOXACIN","LEVOFLOXACIN","MOXIFLOXACIN",
    "SIMVASTATIN","ATORVASTATIN","PARACETAMOL","ACETAMINOPHEN","CHLORAMPHENICOL","NITROFURANTOIN" };
  const int ENAZ_VAKA = 80;   // IC kestirimi oturaklı olsun diye ilac basina en az vaka

  class D { public string ad; public int vaka; public double[] v; public bool refMi; public double tekTerim; public double skor; }

  static double AUC(List<D> hepsi, Func<D,double> skor, HashSet<string> poz) {
    var p = hepsi.Where(x => poz.Contains(x.ad)).Select(skor).ToList();
    var n = hepsi.Where(x => !poz.Contains(x.ad)).Select(skor).ToList();
    if (p.Count == 0 || n.Count == 0) return double.NaN;
    double s = 0; foreach (var a in p) foreach (var b in n) s += a > b ? 1 : (a == b ? 0.5 : 0);
    return s / (p.Count * (double)n.Count);
  }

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
    var tumVaka = File.ReadLines(temiz + @"\vaka.tsv").Skip(1).Select(l => l.Substring(0, l.IndexOf('\t'))).ToList();
    int N = tumVaka.Count;

    // terim -> olumlu vaka kumesi
    var terimVaka = new Dictionary<string, HashSet<string>>();
    foreach (var t in PANEL) terimVaka[t] = new HashSet<string>();
    foreach (var kv in vakaPT) foreach (var pt in kv.Value) { HashSet<string> s; if (terimVaka.TryGetValue(pt, out s)) s.Add(kv.Key); }
    var terimN = PANEL.Select(t => terimVaka[t].Count).ToArray();
    P("[{0}] vaka={1}; panel terimi={2}", etiket, N, PANEL.Length);
    P("  panel terim sayilari: {0}", string.Join("  ", PANEL.Select((t, i) => t + "=" + terimN[i]).Where((x, i) => terimN[i] > 0).Take(40)));

    // ilac -> vaka kumesi
    var ilacVaka = new Dictionary<string, List<string>>();
    foreach (var kv in vakaIlac) foreach (var il in kv.Value) {
      List<string> q; if (!ilacVaka.TryGetValue(il, out q)) { q = new List<string>(); ilacVaka[il] = q; } q.Add(kv.Key); }

    var hepsi = new List<D>();
    foreach (var kv in ilacVaka) {
      if (kv.Value.Count < ENAZ_VAKA) continue;
      var d = new D { ad = kv.Key, vaka = kv.Value.Count, v = new double[PANEL.Length] };
      d.refMi = REF.Any(r => kv.Key.Contains(r));
      var kume = new HashSet<string>(kv.Value);
      for (int i = 0; i < PANEL.Length; i++) {
        double a = kume.Count(x => terimVaka[PANEL[i]].Contains(x));
        double bek = (double)d.vaka * terimN[i] / N;          // bagimsizlik altinda beklenen
        d.v[i] = Math.Log((a + 0.5) / (bek + 0.5), 2);        // kucuk sayilarda cokmeyen IC
      }
      d.tekTerim = d.v[0];                                     // klasik yontem: yalniz "Lactic acidosis"
      hepsi.Add(d);
    }
    var refler = hepsi.Where(x => x.refMi).ToList();
    P("  >= {0} vakasi olan ilac: {1};  bunlardan on kayit referans toksini: {2}", ENAZ_VAKA, hepsi.Count, refler.Count);
    P("  referanslar: {0}", string.Join(", ", refler.Select(x => x.ad + "(" + x.vaka + ")")));
    if (refler.Count < 5) { P("  referans az, atlandi"); File.AppendAllText(kok + @"\sonuclar\parmak_izi.txt", o.ToString(), Encoding.UTF8); return o.ToString(); }

    Func<double[],double[],double> kos = (x, y) => { double a = 0, b = 0, c = 0;
      for (int i = 0; i < x.Length; i++) { a += x[i] * y[i]; b += x[i] * x[i]; c += y[i] * y[i]; }
      return (b <= 0 || c <= 0) ? 0 : a / Math.Sqrt(b * c); };

    // --- LEAVE-ONE-OUT: her ilac icin merkez, o ilac referanssa kendisi disarida birakilarak kurulur
    foreach (var d in hepsi) {
      var kullan = refler.Where(r => r.ad != d.ad).ToList();
      var merkez = new double[PANEL.Length];
      foreach (var r in kullan) for (int i = 0; i < PANEL.Length; i++) merkez[i] += r.v[i] / kullan.Count;
      d.skor = kos(d.v, merkez);
    }
    var poz = new HashSet<string>(refler.Select(x => x.ad));
    double aucTek = AUC(hepsi, x => x.tekTerim, poz), aucPI = AUC(hepsi, x => x.skor, poz);
    double aucKarma = AUC(hepsi, x => x.skor * Math.Max(x.tekTerim, 0) + x.skor, poz);
    P("\n  *** KARSILASTIRMA (bilinen toksinleri geri bulma, Mann-Whitney AUC) ***");
    P("    Klasik tek terimli yontem (yalniz Lactic acidosis IC) : AUC = {0:F3}", aucTek);
    P("    Mitokondriyal parmak izi (kosinus, leave-one-out)      : AUC = {0:F3}", aucPI);
    P("    Parmak izi x tek terim (birlesik)                      : AUC = {0:F3}", aucKarma);
    P("    fark (parmak izi - klasik) = {0:+0.000;-0.000}", aucPI - aucTek);

    // --- bilinen toksinlerin siralamasi iki yontemde
    var sTek = hepsi.OrderByDescending(x => x.tekTerim).Select((x, i) => new { x.ad, r = i + 1 }).ToDictionary(x => x.ad, x => x.r);
    var sPI = hepsi.OrderByDescending(x => x.skor).Select((x, i) => new { x.ad, r = i + 1 }).ToDictionary(x => x.ad, x => x.r);
    P("\n  bilinen toksinlerin sirasi ({0} ilac icinde):", hepsi.Count);
    P("    {0,-34} {1,-8} {2,-8} {3}", "ILAC", "klasik", "parmakizi", "kazanc");
    foreach (var r in refler.OrderBy(x => sPI[x.ad]))
      P("    {0,-34} {1,-8} {2,-8} {3:+0;-0}", r.ad, sTek[r.ad], sPI[r.ad], sTek[r.ad] - sPI[r.ad]);
    P("    ORTANCA sira: klasik {0}, parmak izi {1}",
      refler.Select(x => (double)sTek[x.ad]).OrderBy(x => x).ElementAt(refler.Count / 2),
      refler.Select(x => (double)sPI[x.ad]).OrderBy(x => x).ElementAt(refler.Count / 2));

    // --- parmak izine gore en ust siradaki, referansta OLMAYAN ilaclar
    P("\n  parmak izi skoru en yuksek, on kayit listesinde OLMAYAN ilaclar:");
    P("    {0,-34} {1,-7} {2,-8} {3,-10} {4}", "ILAC", "vaka", "skor", "laktat IC", "en guclu panel terimleri");
    foreach (var d in hepsi.Where(x => !x.refMi).OrderByDescending(x => x.skor).Take(30)) {
      var en = Enumerable.Range(0, PANEL.Length).OrderByDescending(i => d.v[i]).Take(3).Where(i => d.v[i] > 0.5)
               .Select(i => PANEL[i] + string.Format(ic, "({0:F1})", d.v[i]));
      P("    {0,-34} {1,-7} {2,-8:F3} {3,-10:F2} {4}", d.ad, d.vaka, d.skor, d.tekTerim, string.Join(", ", en));
    }
    File.AppendAllText(kok + @"\sonuclar\parmak_izi.txt", o.ToString(), Encoding.UTF8);
    return o.ToString();
  }
}
