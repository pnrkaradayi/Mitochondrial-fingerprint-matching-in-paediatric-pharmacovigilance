// Elsevier grafik ozeti (graphical abstract).
// En az 531 x 1328 px isteniyor; burada 1473 x 588 px (ayni en-boy orani) uretiliyor.
// Icindeki mini isi haritasi gercek FAERS matrisinden hesaplanir, temsili degildir.
using System; using System.IO; using System.Linq; using System.Drawing; using System.Drawing.Text;
using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Collections.Generic; using System.Globalization;
public static class GrafikOzet {
  static CultureInfo ic = CultureInfo.InvariantCulture;
  const int S = 3;                 // 491 x 196 tasarim birimi -> 1473 x 588 px
  static Font F(float pt, FontStyle st) { return new Font("Arial", pt * S, st, GraphicsUnit.Pixel); }
  static readonly Color
    MAVI   = Color.FromArgb( 31, 97,164), MAVIA = Color.FromArgb(230,240,250),
    TURUNCU= Color.FromArgb(205, 92, 24), TURA  = Color.FromArgb(253,238,226),
    YESIL  = Color.FromArgb( 26,124, 92), YESA  = Color.FromArgb(229,244,238),
    MOR    = Color.FromArgb(118, 70,150),
    KOYU   = Color.FromArgb( 30, 30, 30), GRI   = Color.FromArgb(120,120,120),
    ACIK   = Color.FromArgb(214,214,214), CKGRI = Color.FromArgb(245,245,245);

  static GraphicsPath Yuvarlak(float x, float y, float w, float h, float r) {
    var p = new GraphicsPath(); if (r*2 > h) r = h/2; if (r*2 > w) r = w/2;
    p.AddArc(x, y, 2*r, 2*r, 180, 90);           p.AddArc(x+w-2*r, y, 2*r, 2*r, 270, 90);
    p.AddArc(x+w-2*r, y+h-2*r, 2*r, 2*r, 0, 90); p.AddArc(x, y+h-2*r, 2*r, 2*r, 90, 90);
    p.CloseFigure(); return p; }
  static void Kutu(Graphics g, float x, float y, float w, float h, float r, Color dolgu, Color cizgi, float kal) {
    using (var p = Yuvarlak(x*S, y*S, w*S, h*S, r*S)) { g.FillPath(new SolidBrush(dolgu), p);
      if (kal > 0) g.DrawPath(new Pen(cizgi, kal*S), p); } }
  static void Sol(Graphics g, string s, Font f, Color c, float x, float y) {
    g.DrawString(s, f, new SolidBrush(c), x*S, y*S); }
  static void Ort(Graphics g, string s, Font f, Color c, float cx, float y) {
    var sz = g.MeasureString(s, f); g.DrawString(s, f, new SolidBrush(c), cx*S - sz.Width/2, y*S); }
  static void Ok(Graphics g, float x1, float y1, float x2, float y2, Color c, float kal, float bas) {
    var pen = new Pen(c, kal*S); pen.EndCap = LineCap.Custom;
    pen.CustomEndCap = new AdjustableArrowCap(bas, bas*1.1f, true);
    g.DrawLine(pen, x1*S, y1*S, x2*S, y2*S); }
  static Color Renk(double z) {
    double t = Math.Max(-1, Math.Min(1, z/2.5));
    if (t >= 0) return Color.FromArgb((int)(255-224*t), (int)(255-158*t), (int)(255-91*t));
    return Color.FromArgb((int)(255-50*-t), (int)(255-115*-t), (int)(255-200*-t)); }

  static readonly string[] PANEL = {
    "Lactic acidosis","Hyperlactacidaemia","Blood lactic acid increased","Mitochondrial toxicity","Mitochondrial cytopathy",
    "Mitochondrial myopathy","Mitochondrial encephalomyopathy","Mitochondrial enzyme deficiency","Mitochondrial DNA mutation",
    "Hepatic steatosis","Steatohepatitis","Hepatic failure","Hepatotoxicity","Rhabdomyolysis","Myopathy","Myopathy toxic",
    "Myoglobinuria","Blood creatine phosphokinase increased","Optic neuropathy","Optic atrophy","Neuropathy peripheral",
    "Polyneuropathy","Deafness neurosensory","Ototoxicity","Hypoacusis","Fanconi syndrome","Fanconi syndrome acquired",
    "Renal tubular acidosis","Lipoatrophy","Lipodystrophy acquired","Cardiomyopathy","Pancreatitis acute","Muscular weakness",
    "Hypoglycaemia","Seizure" };
  // mini isi haritasinda gosterilecek ilaclar (hepsi on kayit referans listesinden)
  static readonly string[] GOSTER = { "ZIDOVUDINE","STAVUDINE","LAMIVUDINE","LINEZOLID","AMIKACIN","CISPLATIN","DOXORUBICIN" };

  static double[][] Matris(string kok) {
    string temiz = Path.GetFullPath(Path.Combine(kok, @"..\veri\temiz"));
    var terimVaka = new Dictionary<string, HashSet<string>>();
    foreach (var t in PANEL) terimVaka[t] = new HashSet<string>();
    foreach (var l in File.ReadLines(temiz + @"\reaksiyon.tsv").Skip(1)) {
      int i = l.IndexOf('\t'); if (i < 0) continue;
      HashSet<string> s; if (terimVaka.TryGetValue(l.Substring(i+1), out s)) s.Add(l.Substring(0, i)); }
    var ilacVaka = new Dictionary<string, HashSet<string>>();
    foreach (var l in File.ReadLines(temiz + @"\ilac.tsv").Skip(1)) {
      var c = l.Split('\t'); if (c.Length < 5) continue; if (c[2] != "PS" && c[2] != "SS") continue;
      string et = (string.IsNullOrWhiteSpace(c[4]) ? c[3] : c[4]).Trim().TrimEnd('.').ToUpperInvariant();
      if (et.Length < 3) continue;
      HashSet<string> q; if (!ilacVaka.TryGetValue(et, out q)) { q = new HashSet<string>(); ilacVaka[et] = q; } q.Add(c[0]); }
    int N = File.ReadLines(temiz + @"\vaka.tsv").Skip(1).Count();
    int FN = PANEL.Length;
    var terimN = PANEL.Select(t => terimVaka[t].Count).ToArray();
    var ad = new List<string>(); var X = new List<double[]>();
    foreach (var kv in ilacVaka) { if (kv.Value.Count < 80) continue;
      var v = new double[FN];
      for (int i = 0; i < FN; i++) { double a = kv.Value.Count(x => terimVaka[PANEL[i]].Contains(x));
        double bek = (double)kv.Value.Count * terimN[i] / N; v[i] = Math.Log((a+0.5)/(bek+0.5), 2); }
      ad.Add(kv.Key); X.Add(v); }
    for (int i = 0; i < FN; i++) { double m = X.Average(v => v[i]);
      double sd = Math.Sqrt(X.Average(v => (v[i]-m)*(v[i]-m))); if (sd < 1e-9) sd = 1;
      foreach (var v in X) v[i] = (v[i]-m)/sd; }
    var cik = new List<double[]>();
    foreach (var g in GOSTER) { int k = ad.IndexOf(g); cik.Add(k >= 0 ? X[k] : new double[FN]); }
    return cik.ToArray();
  }

  public static string Uret(string kok) {
    var mat = Matris(kok);
    int W = 491*S, H = 196*S;
    var b = new Bitmap(W, H); var g = Graphics.FromImage(b);
    g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    g.Clear(Color.White);
    var fH  = F(6.3f, FontStyle.Bold);    // sutun basligi
    var fB  = F(6.9f, FontStyle.Bold);    // vurgu
    var fN  = F(15f,  FontStyle.Bold);    // buyuk sayi
    var fM  = F(9.5f, FontStyle.Bold);    // orta sayi
    var fT  = F(6.1f, FontStyle.Regular);
    var fS  = F(5.3f, FontStyle.Regular);
    var fI  = F(5.3f, FontStyle.Italic);

    // ---------- sutun 1: veri ----------
    float c1 = 6, w1 = 132;
    Kutu(g, c1, 6, w1, 13, 2.5f, MAVI, MAVI, 0);
    Sol(g, "PAEDIATRIC SAFETY REPORTS", fH, Color.White, c1+5, 8.6f);
    Kutu(g, c1, 24, w1, 42, 3, MAVIA, MAVI, 0.8f);
    Sol(g, "FAERS  ·  United States", fB, MAVI, c1+6, 27);
    Sol(g, "385,949", fN, KOYU, c1+6, 35);
    Sol(g, "de-duplicated reports, age < 18", fS, GRI, c1+6, 53);
    Kutu(g, c1, 70, w1, 42, 3, MAVIA, MAVI, 0.8f);
    Sol(g, "JADER  ·  Japan", fB, MAVI, c1+6, 73);
    Sol(g, "1,072,352", fN, KOYU, c1+6, 81);
    Sol(g, "independent replication cohort", fS, GRI, c1+6, 99);
    Sol(g, "Suspect drugs only, mapped to active", fS, GRI, c1+4, 118);
    Sol(g, "ingredient; outcomes in MedDRA terms.", fS, GRI, c1+4, 126);
    Sol(g, "Canada Vigilance screened and reported", fS, GRI, c1+4, 138);
    Sol(g, "as underpowered (38 Tier-1 reports).", fS, GRI, c1+4, 146);

    Ok(g, c1+w1+3, 83, c1+w1+15, 83, GRI, 1.5f, 3.4f);

    // ---------- sutun 2: yontem ----------
    float c2 = 156, w2 = 168;
    Kutu(g, c2, 6, w2, 13, 2.5f, TURUNCU, TURUNCU, 0);
    Sol(g, "MITOCHONDRIAL FINGERPRINT", fH, Color.White, c2+5, 8.6f);
    Kutu(g, c2, 24, w2, 93, 3, TURA, TURUNCU, 0.8f);
    // mitokondri simgesi
    float mx = c2+8, my = 29, mw = 40, mh = 30;
    g.FillEllipse(new SolidBrush(Color.FromArgb(252,241,228)), mx*S, my*S, mw*S, mh*S);
    g.DrawEllipse(new Pen(TURUNCU, 1.1f*S), mx*S, my*S, mw*S, mh*S);
    using (var el = new GraphicsPath()) { el.AddEllipse((mx+2)*S, (my+2)*S, (mw-4)*S, (mh-4)*S);
      g.SetClip(new Region(el), CombineMode.Replace);
      for (int i = 0; i < 4; i++) { float cx = mx+5+i*8; bool ust = i%2 == 0;
        float cy = ust ? my+1 : my+mh-12;
        using (var p = Yuvarlak(cx*S, cy*S, 4*S, 11*S, 2*S)) {
          g.FillPath(new SolidBrush(Color.FromArgb(252,241,228)), p);
          g.DrawPath(new Pen(Color.FromArgb(224,180,138), 0.8f*S), p); } }
      g.ResetClip(); }
    g.DrawEllipse(new Pen(MOR, 1.2f*S), (mx+16)*S, (my+12)*S, 8*S, 6*S);
    Ort(g, "35-term panel", fS, TURUNCU, mx+mw/2, my+mh+2);
    // mini isi haritasi -- gercek matristen
    float hx = c2+54, hy = 28, cw = 7.6f, ch = 4.5f;
    for (int r = 0; r < mat.Length; r++)
      for (int j = 0; j < 14; j++)
        g.FillRectangle(new SolidBrush(Renk(mat[r][j])), (hx+j*cw)*S, (hy+r*ch)*S, (cw-0.7f)*S, (ch-0.7f)*S);
    Sol(g, "7 reference toxins × first 14 panel terms,", fS, GRI, hx, hy+7*ch+2);
    Sol(g, "standardised information component", fS, GRI, hx, hy+7*ch+9);
    // yontem satirlari
    float ly = 74;
    string[,] adim = { {"1", "IC vector per drug over the 35-term panel"},
                       {"2", "z-scored across drugs, so rare specific terms count"},
                       {"3", "class-weighted ridge logistic on reference toxins"} };
    for (int i = 0; i < 3; i++) {
      Kutu(g, c2+6, ly+i*9.5f, 6, 6, 1.4f, TURUNCU, TURUNCU, 0);
      Ort(g, adim[i,0], fS, Color.White, c2+9, ly+i*9.5f+0.4f);
      Sol(g, adim[i,1], fT, KOYU, c2+15, ly+i*9.5f-0.4f); }
    Sol(g, "Report count is never a feature: the model cannot learn that", fI, TURUNCU, c2+6, 102);
    Sol(g, "heavily reported drugs are toxic.", fI, TURUNCU, c2+6, 109);
    Sol(g, "No chemical structure, no assay, no patient-level data.", fS, GRI, c2+4, 126);
    Sol(g, "Portable to any reporting system coded in MedDRA.", fS, GRI, c2+4, 134);

    Ok(g, c2+w2+3, 83, c2+w2+15, 83, GRI, 1.5f, 3.4f);

    // ---------- sutun 3: sonuc ----------
    float c3 = 342, w3 = 143;
    Kutu(g, c3, 6, w3, 13, 2.5f, YESIL, YESIL, 0);
    Sol(g, "RECOVERY OF KNOWN TOXINS", fH, Color.White, c3+5, 8.6f);
    Kutu(g, c3, 24, w3, 88, 3, YESA, YESIL, 0.8f);
    // AUC cubuklari: 0.50 -> 0.80 araligi
    float bx = c3+37, bw = 68;
    Func<double,float> U = v => (float)((v-0.50)/0.30) * bw;
    string[] et = { "lactate only", "fingerprint" };
    double[] au = { 0.619, 0.759 };
    Color[] bc = { Color.FromArgb(150,150,150), MAVI };
    for (int i = 0; i < 2; i++) { float y = 31 + i*15;
      Sol(g, et[i], fT, KOYU, c3+5, y+1.6f);
      Kutu(g, bx, y, U(au[i]), 8, 1.3f, bc[i], bc[i], 0);
      Sol(g, au[i].ToString("F3", ic), fB, bc[i], bx+U(au[i])+3, y+1.3f); }
    g.DrawLine(new Pen(ACIK, 0.8f*S), bx*S, 29*S, bx*S, 55*S);
    Sol(g, "AUC against the pre-registered reference list,", fS, GRI, c3+5, 60);
    Sol(g, "leave-one-out over 802 drugs", fS, GRI, c3+5, 67);
    g.DrawLine(new Pen(ACIK, 0.8f*S), (c3+5)*S, 76*S, (c3+w3-5)*S, 76*S);
    Sol(g, "median rank", fT, KOYU, c3+5, 84);
    Sol(g, "273", fM, GRI, c3+58, 82);
    Sol(g, "→", fM, KOYU, c3+80, 82);
    Sol(g, "101", fM, MAVI, c3+95, 82);
    Sol(g, "toxins in top 50", fT, KOYU, c3+5, 99);
    Sol(g, "13", fM, GRI, c3+58, 97);
    Sol(g, "→", fM, KOYU, c3+80, 97);
    Sol(g, "21", fM, MAVI, c3+95, 97);
    Sol(g, "An earlier, unstandardised version of the", fS, GRI, c3+4, 126);
    Sol(g, "method scored 0.524 — below baseline. That", fS, GRI, c3+4, 134);
    Sol(g, "failure is reported in the paper, not omitted.", fS, GRI, c3+4, 142);

    // ---------- alt bant ----------
    Kutu(g, 6, 160, 479, 30, 3, CKGRI, ACIK, 0.8f);
    Sol(g, "Pre-registered screen of 385,949 paediatric reports", fB, KOYU, 12, 165);
    string[,] son = { {"70","drugs signal"}, {"51","absent from the toxin list"},
                      {"29","survive every control"}, {"2 countries","antiretrovirals and β2 agonists replicate"} };
    float sx = 12;
    for (int i = 0; i < 4; i++) {
      Sol(g, son[i,0], fB, i == 3 ? TURUNCU : MAVI, sx, 176);
      var wd = g.MeasureString(son[i,0], fB).Width / S;
      Sol(g, son[i,1], fT, KOYU, sx+wd+3, 176.6f);
      sx += wd + 6 + g.MeasureString(son[i,1], fT).Width / S + 10;
      if (i < 3) { g.DrawLine(new Pen(ACIK, 0.8f*S), (sx-6)*S, 174*S, (sx-6)*S, 185*S); } }

    var yol = kok + @"\makale\grafik_ozet.png";
    b.Save(yol, ImageFormat.Png); g.Dispose(); b.Dispose();
    return "yazildi: " + yol + "  (" + W + " x " + H + " px)";
  }
}
