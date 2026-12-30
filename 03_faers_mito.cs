// FAERS pediatrik mitokondriyal toksisite taramasi.
// TASARIM FAERS_ON_KAYIT.md'de HICBIR SINYAL OLCULMEDEN yazildi (29 Aralik 2026).
// Birincil analiz yalniz on kayitta yazili terimleri kullanir. Veride bulunan ama on kayitta
// olmayan mitokondri terimleri AYRI ve acikca isaretli ikincil analizde raporlanir (kume 1b).
using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class FaersMito {
  static CultureInfo ic = CultureInfo.InvariantCulture; static StringBuilder o = new StringBuilder();
  static void P(string s, params object[] a) { o.AppendLine(string.Format(ic, s, a)); }

  // ---- ON KAYITTAKI terimler (degistirilmedi)
  static readonly string[] K1 = { "Mitochondrial toxicity","Mitochondrial DNA depletion","Mitochondrial myopathy",
    "Mitochondrial encephalomyopathy","Mitochondrial cytopathy","Lactic acidosis","Hyperlactacidaemia",
    "Blood lactic acid increased","Lactic acidaemia" };
  // ---- 1b: on kayit disinda kalan, adinda mitokondri/laktat gecen terimler (mekanik kural, sonuca bakilmadan tanimli)
  static readonly string[] K1b_ek = { "Mitochondrial enzyme deficiency","Mitochondrial DNA mutation",
    "Acquired mitochondrial DNA mutation","CSF lactate increased","Lactate pyruvate ratio increased","Lactate pyruvate ratio abnormal" };
  static readonly string[] K2_ek = { "Hepatic steatosis","Steatohepatitis","Hepatic failure","Acute hepatic failure","Hepatotoxicity",
    "Rhabdomyolysis","Myopathy","Myopathy toxic","Myoglobinuria","Blood creatine phosphokinase increased","Optic neuropathy",
    "Optic atrophy","Toxic optic neuropathy","Neuropathy peripheral","Polyneuropathy","Deafness neurosensory","Ototoxicity",
    "Hypoacusis","Fanconi syndrome acquired","Fanconi syndrome","Renal tubular acidosis","Lipoatrophy","Lipodystrophy acquired",
    "Cardiomyopathy","Pancreatitis acute" };
  static readonly string[] K3_ek = { "Metabolic acidosis","Hypoglycaemia","Failure to thrive","Developmental delay",
    "Encephalopathy","Seizure","Muscular weakness","Fatigue" };
  // mitokondriyal hastaligin kendisini gosteren PT'ler: dayaniklilik adiminda vaka dislama icin
  static readonly string[] MITO_HASTALIK = { "Mitochondrial cytopathy","Mitochondrial encephalomyopathy","Mitochondrial myopathy",
    "MELAS syndrome","Leigh's disease","Leigh syndrome","Kearns-Sayre syndrome","Mitochondrial enzyme deficiency",
    "Mitochondrial DNA mutation","Acquired mitochondrial DNA mutation","Leber's hereditary optic neuropathy","Alpers disease" };

  // ---- ON KAYITTAKI bilinen toksin listesi (degistirilmedi)
  static readonly string[] A_LISTE = { "ZIDOVUDINE","STAVUDINE","DIDANOSINE","ZALCITABINE","LAMIVUDINE","ABACAVIR","EMTRICITABINE",
    "TENOFOVIR","ENTECAVIR","TELBIVUDINE","ADEFOVIR","VALPROIC","VALPROATE","DIVALPROEX","LINEZOLID","TEDIZOLID",
    "GENTAMICIN","AMIKACIN","TOBRAMYCIN","STREPTOMYCIN","NEOMYCIN","KANAMYCIN","PROPOFOL","METFORMIN","SALICYL","ASPIRIN",
    "DOXORUBICIN","DAUNORUBICIN","IDARUBICIN","EPIRUBICIN","CISPLATIN","CARBOPLATIN","AMIODARONE","DOXYCYCLINE","TIGECYCLINE",
    "MINOCYCLINE","CIPROFLOXACIN","LEVOFLOXACIN","MOXIFLOXACIN","SIMVASTATIN","ATORVASTATIN","ROSUVASTATIN","PRAVASTATIN",
    "PARACETAMOL","ACETAMINOPHEN","CHLORAMPHENICOL","NITROFURANTOIN" };
  static readonly string[] B_LISTE = { "RIBAVIRIN","INTERFERON","FLUTAMIDE","TROGLITAZONE","ROSIGLITAZONE","PIOGLITAZONE",
    "ISONIAZID","RIFAMPIN","RIFAMPICIN","CLOZAPINE","OLANZAPINE","RISPERIDONE","TACROLIMUS","CICLOSPORIN","CYCLOSPORINE",
    "HYDROXYCHLOROQUINE","CHLOROQUINE","BORTEZOMIB","THALIDOMIDE" };

  class Sonuc { public string ilac; public int a, b, c, d; public double ror, lo, hi, prr, ki2, ic025; public string liste; public string ptler; }

  static Sonuc Hesapla(string ilac, int a, int b, int c, int d) {
    var s = new Sonuc { ilac = ilac, a = a, b = b, c = c, d = d };
    s.ror = ((double)a * d) / ((double)b * c);
    double se = Math.Sqrt(1.0/a + 1.0/b + 1.0/c + 1.0/d);
    s.lo = Math.Exp(Math.Log(s.ror) - 1.96 * se); s.hi = Math.Exp(Math.Log(s.ror) + 1.96 * se);
    s.prr = ((double)a / (a + b)) / ((double)c / (c + d));
    double N = (double)a + b + c + d;
    double ea = (double)(a + b) * (a + c) / N, eb = (double)(a + b) * (b + d) / N,
           ec = (double)(c + d) * (a + c) / N, ed = (double)(c + d) * (b + d) / N;
    Func<double,double,double> y = (ob, ex) => Math.Pow(Math.Abs(ob - ex) - 0.5, 2) / ex;
    s.ki2 = y(a, ea) + y(b, eb) + y(c, ec) + y(d, ed);
    double icv = Math.Log((a * N) / ((double)(a + b) * (a + c)), 2);
    s.ic025 = icv - 3.3 * Math.Pow(a, -0.5) - 2.0 * Math.Pow(a, -1.5);
    return s;
  }
  static bool Sinyal(Sonuc s) { return s.a >= 3 && s.lo > 1 && s.prr >= 2 && s.ki2 >= 4 && s.ic025 > 0; }
  static string Liste(string ilac) {
    foreach (var x in A_LISTE) if (ilac.Contains(x)) return "A";
    foreach (var x in B_LISTE) if (ilac.Contains(x)) return "B";
    return "-";
  }

  public static string Calistir(string kok, string temiz) {
    // --- reaksiyonlar
    var vakaPT = new Dictionary<string, List<string>>();
    foreach (var l in File.ReadLines(temiz + @"\reaksiyon.tsv").Skip(1)) {
      int i = l.IndexOf('\t'); if (i < 0) continue; string id = l.Substring(0, i), pt = l.Substring(i + 1);
      List<string> q; if (!vakaPT.TryGetValue(id, out q)) { q = new List<string>(); vakaPT[id] = q; } q.Add(pt);
    }
    // --- ilaclar (yalniz suphelenilen: PS/SS)
    var vakaIlac = new Dictionary<string, HashSet<string>>();
    foreach (var l in File.ReadLines(temiz + @"\ilac.tsv").Skip(1)) {
      var c = l.Split('\t'); if (c.Length < 5) continue; if (c[2] != "PS" && c[2] != "SS") continue;
      string et = (string.IsNullOrWhiteSpace(c[4]) ? c[3] : c[4]).Trim().TrimEnd('.').ToUpperInvariant();
      if (et.Length < 3) continue;
      HashSet<string> q; if (!vakaIlac.TryGetValue(c[0], out q)) { q = new HashSet<string>(); vakaIlac[c[0]] = q; } q.Add(et);
    }
    var tumVaka = new HashSet<string>(File.ReadLines(temiz + @"\vaka.tsv").Skip(1).Select(l => l.Substring(0, l.IndexOf('\t'))));
    P("vaka={0}  reaksiyonu olan={1}  suphe ilaci olan={2}", tumVaka.Count, vakaPT.Count, vakaIlac.Count);

    var k1 = new HashSet<string>(K1, StringComparer.OrdinalIgnoreCase);
    var k1b = new HashSet<string>(K1.Concat(K1b_ek), StringComparer.OrdinalIgnoreCase);
    var k2 = new HashSet<string>(K1.Concat(K1b_ek).Concat(K2_ek), StringComparer.OrdinalIgnoreCase);
    var k3 = new HashSet<string>(K1.Concat(K1b_ek).Concat(K2_ek).Concat(K3_ek), StringComparer.OrdinalIgnoreCase);
    var mh = new HashSet<string>(MITO_HASTALIK, StringComparer.OrdinalIgnoreCase);

    var kumeler = new[] { new { ad = "KADEME 1 (on kayit, BIRINCIL)", set = k1 }, new { ad = "Kademe 1b (+ mekanik mito/laktat terimleri)", set = k1b },
                          new { ad = "Kademe 2 (organ imzalari)", set = k2 }, new { ad = "Kademe 3 (genis, ozgulluk sinamasi)", set = k3 } };
    var tumSonuc = new Dictionary<string, List<Sonuc>>();

    foreach (var km in kumeler) {
      var olumlu = new HashSet<string>(vakaPT.Where(kv => kv.Value.Any(p => km.set.Contains(p))).Select(kv => kv.Key));
      int N = tumVaka.Count, Nolumlu = olumlu.Count;
      P("\n================ {0}", km.ad);
      P("  olay tasiyan vaka: {0} / {1}  (%{2:F3})", Nolumlu, N, 100.0 * Nolumlu / N);
      var ilacVaka = new Dictionary<string, int>(); var ilacOlumlu = new Dictionary<string, int>();
      foreach (var kv in vakaIlac) { bool pos = olumlu.Contains(kv.Key);
        foreach (var il in kv.Value) { ilacVaka[il] = 1 + (ilacVaka.ContainsKey(il) ? ilacVaka[il] : 0);
          if (pos) ilacOlumlu[il] = 1 + (ilacOlumlu.ContainsKey(il) ? ilacOlumlu[il] : 0); } }
      var sonuclar = new List<Sonuc>();
      foreach (var kv in ilacOlumlu) {
        int a = kv.Value, ab = ilacVaka[kv.Key], b = ab - a, c = Nolumlu - a, d = N - ab - c;
        if (a < 3 || b < 1 || c < 1 || d < 1) continue;
        var s = Hesapla(kv.Key, a, b, c, d); s.liste = Liste(kv.Key);
        if (Sinyal(s)) { var ptl = vakaIlac.Where(x => x.Value.Contains(kv.Key) && olumlu.Contains(x.Key))
              .SelectMany(x => vakaPT[x.Key]).Where(p => km.set.Contains(p)).GroupBy(p => p)
              .OrderByDescending(g => g.Count()).Take(3).Select(g => g.Key + "(" + g.Count() + ")");
          s.ptler = string.Join(", ", ptl); sonuclar.Add(s); }
      }
      sonuclar = sonuclar.OrderByDescending(s => s.a).ToList(); tumSonuc[km.ad] = sonuclar;
      P("  sinyal olcutunu gecen ilac: {0}  (A listesi {1}, B listesi {2}, LISTEDE YOK {3})",
        sonuclar.Count, sonuclar.Count(s => s.liste == "A"), sonuclar.Count(s => s.liste == "B"), sonuclar.Count(s => s.liste == "-"));
      if (km.set == k1 || km.set == k1b) {
        P("  {0,-32} {1,-5} {2,-7} {3,-22} {4,-7} {5,-8} {6,-7} {7}", "ILAC", "a", "liste", "ROR [%95 GA]", "PRR", "ki2", "IC025", "basta gelen PT");
        foreach (var s in sonuclar) P("  {0,-32} {1,-5} {2,-7} {3,6:F2} [{4,5:F2};{5,7:F2}] {6,-7:F2} {7,-8:F1} {8,-7:F2} {9}",
          s.ilac.Length > 31 ? s.ilac.Substring(0, 31) : s.ilac, s.a, s.liste, s.ror, s.lo, s.hi, s.prr, s.ki2, s.ic025, s.ptler);
      } else {
        foreach (var s in sonuclar.Where(x => x.liste == "-").Take(25))
          P("    LISTEDE YOK: {0,-32} a={1,-5} ROR={2:F2} [{3:F2};{4:F2}]", s.ilac, s.a, s.ror, s.lo, s.hi);
      }
    }

    // ---- KURAL 2: yeni ilaclar
    var birincil = tumSonuc["KADEME 1 (on kayit, BIRINCIL)"];
    var yeni = birincil.Where(s => s.liste == "-").ToList();
    P("\n================ KURAL 2 (onemsizlik): birincil analizde listede olmayan ilac sayisi = {0} (esik 5)", yeni.Count);

    // ---- KURAL 3: dayaniklilik
    P("\n================ KURAL 3 (dayaniklilik): yeni ilaclarin denetimi");
    var olumlu1 = new HashSet<string>(vakaPT.Where(kv => kv.Value.Any(p => k1.Contains(p))).Select(kv => kv.Key));
    var bilinenler = new HashSet<string>(A_LISTE.Concat(B_LISTE));
    foreach (var s in yeni) {
      // (a) birlikte bilinen toksin bildirilmis vakalari cikar  (b) mitokondriyal hastalik PT'si tasiyan vakalari cikar
      var kalan = new HashSet<string>(vakaIlac.Where(kv => {
        if (!kv.Value.Contains(s.ilac)) return false;
        foreach (var il in kv.Value) if (il != s.ilac && bilinenler.Any(x => il.Contains(x))) return false;
        List<string> pts; if (vakaPT.TryGetValue(kv.Key, out pts) && pts.Any(p => mh.Contains(p))) return false;
        return true; }).Select(kv => kv.Key));
      int a2 = kalan.Count(x => olumlu1.Contains(x)), ab2 = kalan.Count;
      if (a2 < 3 || ab2 - a2 < 1) { P("   {0,-32} denetimden sonra a={1} -> DUSTU", s.ilac, a2); continue; }
      int N = tumVaka.Count, Nolumlu = olumlu1.Count;
      var s2 = Hesapla(s.ilac, a2, ab2 - a2, Nolumlu - a2, N - ab2 - (Nolumlu - a2));
      P("   {0,-32} a: {1}->{2}  ROR: {3:F2}->{4:F2} [{5:F2};{6:F2}]  {7}", s.ilac, s.a, a2, s.ror, s2.ror, s2.lo, s2.hi, Sinyal(s2) ? "AYAKTA" : "dustu");
    }

    // ---- KURAL 4: ozgulluk
    P("\n================ KURAL 4 (ozgulluk): ayni ilaclarin Kademe 1 ve Kademe 3 ROR'lari");
    var k3s = tumSonuc["Kademe 3 (genis, ozgulluk sinamasi)"].ToDictionary(x => x.ilac, x => x);
    int dar = 0, genis = 0;
    foreach (var s in birincil) { Sonuc g; if (!k3s.TryGetValue(s.ilac, out g)) { dar++; continue; }
      if (s.ror > g.ror) dar++; else genis++; }
    P("   Kademe 1'de daha guclu: {0} ilac;  Kademe 3'te daha guclu: {1} ilac", dar, genis);
    P("   (Kademe 3 daha guclu cikarsa olculen sey mitokondriyal toksisite degil genel hastalik siddetidir)");

    File.WriteAllText(kok + @"\sonuclar\faers_mito_sonuc.txt", o.ToString(), Encoding.UTF8);
    return o.ToString();
  }
}
