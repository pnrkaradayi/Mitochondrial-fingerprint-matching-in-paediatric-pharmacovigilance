// BAGIMSIZ YINELEME: JADER (Japonya Farmasotik ve Tibbi Cihaz Ajansi spontan bildirim veritabani).
// FAERS'ten tamamen ayri bir ulke, ayri bildirim sistemi, ayri ilac pazari.
// Japonca terimler kaynak dosyada kodlama sorunu cikarmasin diye \u kacislariyla yazildi.
//   \u4E73\u9178\u30A2\u30B7\u30C9\u30FC\u30B7\u30B9 = Lactic acidosis
//   \u9AD8\u4E73\u9178\u8840\u75C7             = Hyperlactacidaemia
//   \u8840\u4E2D\u4E73\u9178\u5897\u52A0       = Blood lactic acid increased
//   \u30DF\u30C8\u30B3\u30F3\u30C9\u30EA\u30A2 = "mitokondri" (icinde gecen her olay; anti-mitokondriyal antikor haric)
using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class JaderYin {
  static CultureInfo ic = CultureInfo.InvariantCulture; static StringBuilder o = new StringBuilder();
  static void P(string s, params object[] a) { o.AppendLine(string.Format(ic, s, a)); }
  const string LAKTIK = "\u4E73\u9178\u30A2\u30B7\u30C9\u30FC\u30B7\u30B9";
  const string HIPER  = "\u9AD8\u4E73\u9178\u8840\u75C7";
  const string KANLAK = "\u8840\u4E2D\u4E73\u9178\u5897\u52A0";
  const string MITO   = "\u30DF\u30C8\u30B3\u30F3\u30C9\u30EA\u30A2";
  const string ANTI   = "\u6297";                 // "anti-" ; anti-mitokondriyal antikor disarida
  const string SUPHE  = "\u88AB\u7591\u85AC";     // supheli ilac
  static readonly string[] COCUK = { "10\u6B73\u672A\u6E80", "10\u6B73\u4EE3", "\u65B0\u751F\u5150", "\u4E73\u5150", "\u5E7C\u5150" };

  static bool Kademe1(string pt) {
    if (pt == LAKTIK || pt == HIPER || pt == KANLAK) return true;
    if (pt.Contains(MITO) && !pt.StartsWith(ANTI)) return true;
    return false;
  }
  class S { public string ad; public int a, b; public double ror, lo, hi, prr, ki2, ic025; }

  public static string Calistir(string kok, string jader) {
    var enc = Encoding.GetEncoding(932);
    // --- demo: id -> yas
    var yas = new Dictionary<string, string>();
    foreach (var l in File.ReadLines(jader + @"\demo202612.csv", enc).Skip(1)) {
      var c = l.Split(','); if (c.Length < 4) continue; yas[c[0]] = c[3]; }
    // --- reac: id -> Kademe1 var mi
    var olumlu = new HashSet<string>(); var gorulen = new Dictionary<string,int>();
    foreach (var l in File.ReadLines(jader + @"\reac202612.csv", enc).Skip(1)) {
      var c = l.Split(','); if (c.Length < 4) continue;
      if (Kademe1(c[3])) { olumlu.Add(c[0]); gorulen[c[3]] = 1 + (gorulen.ContainsKey(c[3]) ? gorulen[c[3]] : 0); } }
    // --- drug: id -> supheli etken maddeler
    var vakaIlac = new Dictionary<string, HashSet<string>>();
    foreach (var l in File.ReadLines(jader + @"\drug202612.csv", enc).Skip(1)) {
      var c = l.Split(','); if (c.Length < 5) continue; if (c[3] != SUPHE) continue;
      string et = c[4].Trim(); if (et.Length < 2) continue;
      HashSet<string> q; if (!vakaIlac.TryGetValue(c[0], out q)) { q = new HashSet<string>(); vakaIlac[c[0]] = q; } q.Add(et); }

    P("JADER: demo={0}  Kademe1 olayi olan vaka={1}  supheli ilaci olan vaka={2}", yas.Count, olumlu.Count, vakaIlac.Count);
    P("Kademe1 olaylarinin dagilimi:");
    foreach (var kv in gorulen.OrderByDescending(x => x.Value)) P("   {0}  {1}", kv.Key, kv.Value);

    foreach (var kohort in new[] { "TUM YASLAR", "COCUK (<20)" }) {
      var idler = kohort == "TUM YASLAR" ? new HashSet<string>(yas.Keys)
                 : new HashSet<string>(yas.Where(kv => COCUK.Any(x => kv.Value == x)).Select(kv => kv.Key));
      int N = idler.Count; var pos = new HashSet<string>(olumlu.Where(idler.Contains)); int Np = pos.Count;
      P("\n================ JADER {0}: vaka={1}  Kademe1={2} (%{3:F3})", kohort, N, Np, 100.0 * Np / Math.Max(N,1));
      if (Np < 20) { P("   olay sayisi az, atlandi"); continue; }
      var tum = new Dictionary<string,int>(); var olm = new Dictionary<string,int>();
      foreach (var id in idler) { HashSet<string> ils; if (!vakaIlac.TryGetValue(id, out ils)) continue;
        bool p = pos.Contains(id);
        foreach (var il in ils) { tum[il] = 1 + (tum.ContainsKey(il) ? tum[il] : 0);
          if (p) olm[il] = 1 + (olm.ContainsKey(il) ? olm[il] : 0); } }
      var son = new List<S>();
      foreach (var kv in olm) { int a = kv.Value, ab = tum[kv.Key], b = ab - a, c = Np - a, d = N - ab - c;
        if (a < 3 || b < 1 || c < 1 || d < 1) continue;
        var s = new S { ad = kv.Key, a = a, b = b };
        s.ror = (double)a * d / ((double)b * c);
        double se = Math.Sqrt(1.0/a + 1.0/b + 1.0/c + 1.0/d);
        s.lo = Math.Exp(Math.Log(s.ror) - 1.96*se); s.hi = Math.Exp(Math.Log(s.ror) + 1.96*se);
        s.prr = ((double)a/(a+b)) / ((double)c/(c+d));
        double Nn = (double)a+b+c+d, ea=(double)(a+b)*(a+c)/Nn, eb=(double)(a+b)*(b+d)/Nn, ecx=(double)(c+d)*(a+c)/Nn, ed=(double)(c+d)*(b+d)/Nn;
        Func<double,double,double> y = (ob,ex) => Math.Pow(Math.Abs(ob-ex)-0.5,2)/ex;
        s.ki2 = y(a,ea)+y(b,eb)+y(c,ecx)+y(d,ed);
        s.ic025 = Math.Log((a*Nn)/((double)(a+b)*(a+c)),2) - 3.3*Math.Pow(a,-0.5) - 2.0*Math.Pow(a,-1.5);
        if (s.lo > 1 && s.prr >= 2 && s.ki2 >= 4 && s.ic025 > 0) son.Add(s); }
      P("   sinyal olcutunu gecen ilac: {0}", son.Count);
      P("   {0,-40} {1,-6} {2,-24} {3,-7} {4}", "ETKEN (Japonca)", "a", "ROR [%95 GA]", "PRR", "IC025");
      foreach (var s in son.OrderByDescending(x => x.a).Take(60))
        P("   {0,-40} {1,-6} {2,7:F2} [{3,6:F2};{4,8:F2}] {5,-7:F2} {6:F2}", s.ad, s.a, s.ror, s.lo, s.hi, s.prr, s.ic025);
    }
    File.WriteAllText(kok + @"\sonuclar\jader_yineleme.txt", o.ToString(), Encoding.UTF8);
    return o.ToString();
  }
}
