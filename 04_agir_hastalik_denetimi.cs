// Agir hastalik karistiricisi denetimi.
// Sorun: dopamin, noradrenalin, nitroprussid gibi ilaclar soktaki hastaya verilir; laktik asidoz
// ilactan degil soktan geliyor olabilir. ON KAYIT bu karistiriciyi "endikasyon yanliligi" diye
// adiyla sayiyordu; burada uygulaniyor. Iki yontem:
//   (1) Agir hastalik bildirimi tasiyan vakalari tamamen disla.
//   (2) Mantel-Haenszel: agir hastalik var/yok iki katmanda havuzlanmis OR (daha dogru yol).
using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class AgirDenetim {
  static CultureInfo ic = CultureInfo.InvariantCulture; static StringBuilder o = new StringBuilder();
  static void P(string s, params object[] a) { o.AppendLine(string.Format(ic, s, a)); }
  static readonly string[] K1 = { "Mitochondrial toxicity","Mitochondrial DNA depletion","Mitochondrial myopathy",
    "Mitochondrial encephalomyopathy","Mitochondrial cytopathy","Lactic acidosis","Hyperlactacidaemia",
    "Blood lactic acid increased","Lactic acidaemia" };
  // mekanik kural: agir/kritik hastaligi gosteren PT'ler
  static readonly string[] AGIR = { "Respiratory failure","Sepsis","Cardiac arrest","Multiple organ dysfunction syndrome",
    "Septic shock","Cardio-respiratory arrest","Shock","Circulatory collapse","Sepsis neonatal",
    "Hypoxic-ischaemic encephalopathy","Cardiogenic shock","Hypovolaemic shock","Shock haemorrhagic","Resuscitation",
    "Cardiac arrest neonatal","Acute respiratory distress syndrome","Respiratory arrest","Cardiac failure",
    "Hypotension","Bradycardia","Asystole","Pulseless electrical activity","Brain death","Death" };
  static readonly string[] A_LISTE = { "ZIDOVUDINE","STAVUDINE","DIDANOSINE","ZALCITABINE","LAMIVUDINE","ABACAVIR","EMTRICITABINE",
    "TENOFOVIR","ENTECAVIR","TELBIVUDINE","ADEFOVIR","VALPROIC","VALPROATE","DIVALPROEX","LINEZOLID","TEDIZOLID",
    "GENTAMICIN","AMIKACIN","TOBRAMYCIN","STREPTOMYCIN","NEOMYCIN","KANAMYCIN","PROPOFOL","METFORMIN","SALICYL","ASPIRIN",
    "DOXORUBICIN","DAUNORUBICIN","IDARUBICIN","EPIRUBICIN","CISPLATIN","CARBOPLATIN","AMIODARONE","DOXYCYCLINE","TIGECYCLINE",
    "MINOCYCLINE","CIPROFLOXACIN","LEVOFLOXACIN","MOXIFLOXACIN","SIMVASTATIN","ATORVASTATIN","ROSUVASTATIN","PRAVASTATIN",
    "PARACETAMOL","ACETAMINOPHEN","CHLORAMPHENICOL","NITROFURANTOIN" };
  static readonly string[] B_LISTE = { "RIBAVIRIN","INTERFERON","FLUTAMIDE","TROGLITAZONE","ROSIGLITAZONE","PIOGLITAZONE",
    "ISONIAZID","RIFAMPIN","RIFAMPICIN","CLOZAPINE","OLANZAPINE","RISPERIDONE","TACROLIMUS","CICLOSPORIN","CYCLOSPORINE",
    "HYDROXYCHLOROQUINE","CHLOROQUINE","BORTEZOMIB","THALIDOMIDE" };
  static string Liste(string i) { foreach (var x in A_LISTE) if (i.Contains(x)) return "A";
                                  foreach (var x in B_LISTE) if (i.Contains(x)) return "B"; return "-"; }

  public static string Calistir(string kok, string temiz) {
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

    var k1 = new HashSet<string>(K1, StringComparer.OrdinalIgnoreCase);
    var ag = new HashSet<string>(AGIR, StringComparer.OrdinalIgnoreCase);
    var olumlu = new HashSet<string>(vakaPT.Where(kv => kv.Value.Any(p => k1.Contains(p))).Select(kv => kv.Key));
    var agir = new HashSet<string>(vakaPT.Where(kv => kv.Value.Any(p => ag.Contains(p))).Select(kv => kv.Key));
    P("vaka={0}  Kademe1 olayi={1}  agir hastalik bildirimi tasiyan={2} (%{3:F1})",
      tumVaka.Count, olumlu.Count, agir.Count, 100.0 * agir.Count / tumVaka.Count);
    P("Kademe1 olaylarinin agir hastalikla birlikte gelen payi: {0}/{1} = %{2:F1}",
      olumlu.Count(x => agir.Contains(x)), olumlu.Count, 100.0 * olumlu.Count(x => agir.Contains(x)) / olumlu.Count);

    // --- katmanli sayim
    var ilacAll = new Dictionary<string, int[]>(); // [a0,b0,a1,b1] 0=agir degil 1=agir
    foreach (var id in tumVaka) { HashSet<string> ils; if (!vakaIlac.TryGetValue(id, out ils)) continue;
      int k = agir.Contains(id) ? 1 : 0; bool pos = olumlu.Contains(id);
      foreach (var il in ils) { int[] v; if (!ilacAll.TryGetValue(il, out v)) { v = new int[4]; ilacAll[il] = v; }
        if (pos) v[k * 2]++; else v[k * 2 + 1]++; } }
    int[] T = new int[4];
    foreach (var id in tumVaka) { int k = agir.Contains(id) ? 1 : 0; if (olumlu.Contains(id)) T[k * 2]++; else T[k * 2 + 1]++; }

    var satirlar = new List<string>(); int ayakta = 0, dustu = 0, yeniAyakta = 0;
    P("\n{0,-34} {1,-6} {2,-22} {3,-24} {4,-6} {5}", "ILAC", "a", "ham ROR [%95 GA]", "MH OR [%95 GA]", "liste", "sonuc");
    foreach (var kv in ilacAll.OrderByDescending(x => x.Value[0] + x.Value[2])) {
      int a = kv.Value[0] + kv.Value[2], b = kv.Value[1] + kv.Value[3];
      int c = olumlu.Count - a, d = tumVaka.Count - a - b - c;
      if (a < 3 || b < 1 || c < 1 || d < 1) continue;
      double ror = (double)a * d / ((double)b * c);
      double se = Math.Sqrt(1.0/a + 1.0/b + 1.0/c + 1.0/d);
      double rlo = Math.Exp(Math.Log(ror) - 1.96 * se), rhi = Math.Exp(Math.Log(ror) + 1.96 * se);
      double prr = ((double)a / (a + b)) / ((double)c / (c + d));
      if (!(rlo > 1 && prr >= 2)) continue;
      // Mantel-Haenszel, iki katman
      double R = 0, S = 0, pr = 0, pq = 0, qs = 0; bool gecerli = false;
      for (int k = 0; k < 2; k++) {
        double ak = kv.Value[k * 2], bk = kv.Value[k * 2 + 1];
        double ck = T[k * 2] - ak, dk = T[k * 2 + 1] - bk, nk = ak + bk + ck + dk;
        if (nk < 1 || (ak + bk) < 1 || (ck + dk) < 1) continue;
        if (ak > 0) gecerli = true;
        R += ak * dk / nk; S += bk * ck / nk;
        double Pk = (ak + dk) / nk, Qk = (bk + ck) / nk, Rk = ak * dk / nk, Sk = bk * ck / nk;
        pr += Pk * Rk; pq += Pk * Sk + Qk * Rk; qs += Qk * Sk;
      }
      if (!gecerli || R <= 0 || S <= 0) continue;
      double mh = R / S;
      double varLn = pr / (2 * R * R) + pq / (2 * R * S) + qs / (2 * S * S);
      double mlo = Math.Exp(Math.Log(mh) - 1.96 * Math.Sqrt(varLn)), mhi = Math.Exp(Math.Log(mh) + 1.96 * Math.Sqrt(varLn));
      string lst = Liste(kv.Key);
      bool kal = mlo > 1;
      if (kal) { ayakta++; if (lst == "-") yeniAyakta++; } else dustu++;
      satirlar.Add(string.Format(ic, "{0,-34} {1,-6} {2,6:F2} [{3,5:F2};{4,7:F2}] {5,7:F2} [{6,5:F2};{7,7:F2}] {8,-6} {9}",
        kv.Key.Length > 33 ? kv.Key.Substring(0, 33) : kv.Key, a, ror, rlo, rhi, mh, mlo, mhi, lst, kal ? "AYAKTA" : "dustu"));
    }
    foreach (var s in satirlar) P(s);
    P("\nMH sonrasi ayakta: {0}; dusen: {1}; ayakta kalan ve on kayit listesinde OLMAYAN: {2}", ayakta, dustu, yeniAyakta);
    File.WriteAllText(kok + @"\sonuclar\faers_agir_denetim.txt", o.ToString(), Encoding.UTF8);
    return o.ToString();
  }
}
