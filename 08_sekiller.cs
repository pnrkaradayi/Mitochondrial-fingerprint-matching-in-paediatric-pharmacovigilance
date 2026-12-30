// Makale sekilleri. System.Drawing ile PNG uretir (Python/R yok).
using System; using System.IO; using System.Linq; using System.Drawing; using System.Drawing.Text;
using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Collections.Generic; using System.Globalization;
public static class Sekiller {
  static CultureInfo ic = CultureInfo.InvariantCulture;
  const int S = 3; // olcek (yuksek cozunurluk)
  static Font F(float pt, FontStyle st) { return new Font("Arial", pt * S, st, GraphicsUnit.Pixel); }
  static Graphics G(Bitmap b) { var g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias;
    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    g.Clear(Color.White); return g; }
  static readonly Color MAVI = Color.FromArgb(31,97,164), TURUNCU = Color.FromArgb(214,96,20),
    GRI = Color.FromArgb(120,120,120), KOYU = Color.FromArgb(40,40,40), ACIK = Color.FromArgb(205,205,205),
    YESIL = Color.FromArgb(28,135,96), KIRMIZI = Color.FromArgb(178,34,52);

  class R { public string ad; public int vaka, refMi; public double tek, rid; }

  // (fpr,tpr) egrisi ve AUC
  static List<PointF> Roc(List<R> v, Func<R,double> f, out double auc) {
    var s = v.OrderByDescending(f).ToList();
    int P = v.Count(x => x.refMi == 1), N = v.Count - P;
    var pts = new List<PointF> { new PointF(0, 0) }; int tp = 0, fp = 0; double a = 0; int ptp = 0, pfp = 0;
    foreach (var x in s) { if (x.refMi == 1) tp++; else fp++;
      if (fp != pfp) { a += (fp - pfp) * (tp + ptp) / 2.0; pfp = fp; ptp = tp; }
      pts.Add(new PointF((float)fp / N, (float)tp / P)); }
    a += (N - pfp) * (tp + ptp) / 2.0; auc = a / ((double)P * N); return pts;
  }

  public static string Uret(string kok) {
    var sek = kok + @"\makale\overleaf\sekiller";
    Directory.CreateDirectory(sek);
    var v = File.ReadLines(kok + @"\sonuclar\benchmark_veri.tsv").Skip(1).Where(l => l.Length > 3)
      .Select(l => { var c = l.Split('\t'); return new R { ad = c[0], vaka = int.Parse(c[1]), refMi = int.Parse(c[2]),
        tek = double.Parse(c[3], ic), rid = double.Parse(c[4], ic) }; }).ToList();
    double aT, aR; var rT = Roc(v, x => x.tek, out aT); var rR = Roc(v, x => x.rid, out aR);

    // ================= SEKIL 1: (a) ROC, (b) siralama dagilimi
    { int W = 600 * S, H = 290 * S, m = 46 * S;
      var b = new Bitmap(W, H); var g = G(b);
      int pw = 215 * S, ph = 215 * S, x0 = m, y0 = 26 * S;
      // --- (a) ROC
      g.DrawRectangle(new Pen(ACIK, 1f * S), x0, y0, pw, ph);
      for (int i = 1; i < 5; i++) { float t = i / 5f;
        g.DrawLine(new Pen(Color.FromArgb(238,238,238), 1f*S), x0 + t*pw, y0, x0 + t*pw, y0+ph);
        g.DrawLine(new Pen(Color.FromArgb(238,238,238), 1f*S), x0, y0 + t*ph, x0+pw, y0+t*ph); }
      g.DrawLine(new Pen(GRI, 1.2f*S) { DashStyle = DashStyle.Dash }, x0, y0+ph, x0+pw, y0);
      Action<List<PointF>, Color, float> ciz = (p, c, w) => { var q = p.Select(z => new PointF(x0 + z.X*pw, y0+ph - z.Y*ph)).ToArray();
        g.DrawLines(new Pen(c, w*S) { LineJoin = LineJoin.Round }, q); };
      ciz(rT, GRI, 1.9f); ciz(rR, MAVI, 2.6f);
      var fs = F(8.5f, FontStyle.Regular); var fb = F(9.5f, FontStyle.Bold); var fk = F(7.5f, FontStyle.Regular);
      for (int i = 0; i <= 5; i++) { float t = i / 5f; string lb = (t).ToString("0.0", ic);
        g.DrawString(lb, fk, new SolidBrush(KOYU), x0 + t*pw - 9*S, y0+ph + 4*S);
        g.DrawString(lb, fk, new SolidBrush(KOYU), x0 - 20*S, y0+ph - t*ph - 5*S); }
      g.DrawString("False positive rate", fs, new SolidBrush(KOYU), x0 + pw/2 - 42*S, y0+ph + 16*S);
      var sf = new StringFormat(); g.TranslateTransform(x0 - 33*S, y0 + ph/2 + 38*S); g.RotateTransform(-90);
      g.DrawString("True positive rate", fs, new SolidBrush(KOYU), 0, 0, sf); g.ResetTransform();
      g.DrawString("(a)", fb, new SolidBrush(KOYU), x0 - 30*S, y0 - 20*S);
      // efsane
      int lx = x0 + 96*S, ly = y0 + ph - 54*S;
      g.FillRectangle(new SolidBrush(Color.FromArgb(245,255,255,255)), lx-4*S, ly-4*S, 116*S, 32*S);
      g.DrawLine(new Pen(MAVI, 2.6f*S), lx, ly+5*S, lx+16*S, ly+5*S);
      g.DrawString("Fingerprint  AUC " + aR.ToString("0.000", ic), fk, new SolidBrush(KOYU), lx+20*S, ly);
      g.DrawLine(new Pen(GRI, 1.9f*S), lx, ly+19*S, lx+16*S, ly+19*S);
      g.DrawString("Lactate only  AUC " + aT.ToString("0.000", ic), fk, new SolidBrush(KOYU), lx+20*S, ly+14*S);

      // --- (b) siralama dagilimi
      int bx = x0 + pw + 56*S;
      var sT = v.OrderByDescending(z => z.tek).Select((z,i) => new {z.ad, r=i+1}).ToDictionary(z=>z.ad, z=>z.r);
      var sR = v.OrderByDescending(z => z.rid).Select((z,i) => new {z.ad, r=i+1}).ToDictionary(z=>z.ad, z=>z.r);
      var refs = v.Where(z => z.refMi == 1).ToList(); int NN = v.Count;
      g.DrawRectangle(new Pen(ACIK, 1f*S), bx, y0, pw, ph);
      Func<int,float> yy = r => y0 + (float)(r - 1) / NN * ph;
      float cx1 = bx + 52*S, cx2 = bx + 163*S;
      foreach (var r in refs) { float y1 = yy(sT[r.ad]), y2 = yy(sR[r.ad]);
        bool iyi = sR[r.ad] < sT[r.ad];
        g.DrawLine(new Pen(Color.FromArgb(70, iyi ? YESIL : KIRMIZI), 1.1f*S), cx1, y1, cx2, y2); }
      foreach (var r in refs) { float y1 = yy(sT[r.ad]), y2 = yy(sR[r.ad]);
        g.FillEllipse(new SolidBrush(Color.FromArgb(200, GRI)), cx1-2.1f*S, y1-2.1f*S, 4.2f*S, 4.2f*S);
        g.FillEllipse(new SolidBrush(Color.FromArgb(220, MAVI)), cx2-2.1f*S, y2-2.1f*S, 4.2f*S, 4.2f*S); }
      g.DrawString("Lactate", fk, new SolidBrush(KOYU), cx1-16*S, y0-14*S);
      g.DrawString("only", fk, new SolidBrush(KOYU), cx1-11*S, y0-6*S);
      g.DrawString("Fingerprint", fk, new SolidBrush(MAVI), cx2-22*S, y0-14*S);
      double mT = refs.Select(z=>(double)sT[z.ad]).OrderBy(z=>z).ElementAt(refs.Count/2);
      double mR = refs.Select(z=>(double)sR[z.ad]).OrderBy(z=>z).ElementAt(refs.Count/2);
      g.DrawLine(new Pen(KOYU, 1.6f*S), cx1-13*S, yy((int)mT), cx1+13*S, yy((int)mT));
      g.DrawLine(new Pen(MAVI, 1.6f*S), cx2-13*S, yy((int)mR), cx2+13*S, yy((int)mR));
      g.DrawString("median " + mT.ToString("0",ic), fk, new SolidBrush(KOYU), cx1-49*S, yy((int)mT)-5*S);
      g.DrawString("median " + mR.ToString("0",ic), fk, new SolidBrush(MAVI), cx2+16*S, yy((int)mR)-5*S);
      foreach (int r in new[]{1,200,400,600,802}) {
        g.DrawString(r.ToString(), fk, new SolidBrush(GRI), bx+2*S, yy(r)-5*S); }
      g.TranslateTransform(bx - 14*S, y0 + ph/2 + 44*S); g.RotateTransform(-90);
      g.DrawString("rank among 802 drugs", fs, new SolidBrush(KOYU), 0, 0, sf); g.ResetTransform();
      g.DrawString("(b)", fb, new SolidBrush(KOYU), bx - 12*S, y0 - 20*S);
      b.Save(sek + @"\sekil1_benchmark.png", ImageFormat.Png); g.Dispose(); b.Dispose(); }

    // ================= SEKIL 2: ogrenilen agirliklar
    { var w = File.ReadLines(kok + @"\sonuclar\benchmark_agirlik.tsv").Skip(1).Where(l => l.Length > 3)
        .Select(l => { var c = l.Split('\t'); return new { t = c[0], a = double.Parse(c[1], ic) }; })
        .OrderByDescending(z => z.a).ToList();
      int n = w.Count, W = 290*S, rowH = 9*S, H = 30*S + n*rowH;
      var b = new Bitmap(W, H); var g = G(b);
      var fk = F(7.2f, FontStyle.Regular); var fs = F(8.2f, FontStyle.Regular);
      int lab = 128*S, cx = lab + 72*S; double mx = w.Max(z => Math.Abs(z.a)); float half = 66*S;
      g.DrawLine(new Pen(KOYU, 1.1f*S), cx, 20*S, cx, 20*S + n*rowH);
      for (int i = 0; i < n; i++) { float y = 20*S + i*rowH + rowH/2f;
        float len = (float)(w[i].a / mx * half);
        var c = w[i].a >= 0 ? MAVI : TURUNCU;
        g.FillRectangle(new SolidBrush(c), Math.Min(cx, cx+len), y - 2.8f*S, Math.Abs(len), 5.6f*S);
        string t = w[i].t; if (t.Length > 32) t = t.Substring(0, 31) + ".";
        var sz = g.MeasureString(t, fk);
        g.DrawString(t, fk, new SolidBrush(KOYU), lab - sz.Width, y - 5*S); }
      for (int k = -2; k <= 2; k++) { float x = cx + k * half / 2f; double val = k * mx / 2;
        g.DrawLine(new Pen(ACIK, 1f*S), x, 20*S, x, 20*S + n*rowH);
        g.DrawString(val.ToString("0.0", ic), fk, new SolidBrush(GRI), x - 8*S, 20*S + n*rowH + 2*S); }
      g.DrawString("model coefficient", fs, new SolidBrush(KOYU), cx - 34*S, 6*S);
      b.Save(sek + @"\sekil2_agirlik.png", ImageFormat.Png); g.Dispose(); b.Dispose(); }

    // ================= SEKIL 3: iki ulke forest grafigi
    { var veri = new[] {
        new { ad = "Stavudine",            f = 131.98, fl =  95.78, fh = 181.87, j =  37.43, jl = 26.42, jh =  53.04, sin = "A" },
        new { ad = "Didanosine",           f =  91.33, fl =  65.20, fh = 127.93, j =  36.04, jl = 19.42, jh =  66.87, sin = "A" },
        new { ad = "Zidovudine",           f =  42.26, fl =  32.91, fh =  54.28, j =  15.61, jl =  8.96, jh =  27.21, sin = "A" },
        new { ad = "Linezolid",            f =  35.39, fl =  25.70, fh =  48.72, j =  10.49, jl =  8.13, jh =  13.54, sin = "A" },
        new { ad = "Lamivudine",           f =  23.24, fl =  17.24, fh =  31.33, j =  14.11, jl = 10.31, jh =  19.32, sin = "A" },
        new { ad = "Metformin",            f =  16.64, fl =  11.11, fh =  24.91, j =1502.41, jl =1360.29,jh =1659.38, sin = "A" },
        new { ad = "Efavirenz",            f =  14.32, fl =   7.59, fh =  27.01, j =  19.07, jl = 12.53, jh =  29.03, sin = "-" },
        new { ad = "Ritonavir",            f =  13.15, fl =   8.36, fh =  20.69, j =   4.66, jl =  2.32, jh =   9.37, sin = "-" },
        new { ad = "Abacavir",             f =  12.20, fl =   5.72, fh =  26.02, j =   5.50, jl =  2.05, jh =  14.76, sin = "A" },
        new { ad = "Emtricitabine",        f =  11.03, fl =   4.08, fh =  29.80, j =   3.77, jl =  1.79, jh =   7.95, sin = "A" },
        new { ad = "Tenofovir DF",         f =   6.80, fl =   3.03, fh =  15.29, j =   5.65, jl =  2.81, jh =  11.37, sin = "A" },
        new { ad = "Propofol",             f =   5.49, fl =   3.49, fh =   8.64, j =   2.84, jl =  1.86, jh =   4.33, sin = "A" },
        new { ad = "Amlodipine",           f =   2.92, fl =   1.30, fh =   6.53, j =   2.44, jl =  1.69, jh =   3.52, sin = "N" },
        new { ad = "beta2 agonist",        f =  13.42, fl =   9.44, fh =  19.07, j =  18.99, jl = 11.09, jh =  32.50, sin = "N" } };
      int W = 580*S, rowH = 15*S, H = 80*S + veri.Length*rowH;
      var b = new Bitmap(W, H); var g = G(b);
      var fk = F(7.6f, FontStyle.Regular); var fb = F(8.4f, FontStyle.Bold); var fs = F(8.0f, FontStyle.Regular);
      int lab = 108*S; float px0 = lab + 14*S, pw = 410*S;
      double lo = Math.Log10(1.0), hi = Math.Log10(2000.0);
      Func<double,float> X = z => px0 + (float)((Math.Log10(Math.Max(z,1.02)) - lo) / (hi - lo) * pw);
      int top = 44*S;
      // once satir seritleri, sonra izgara: yoksa referans cizgisi ustten boyaniyor
      for (int i = 0; i < veri.Length; i++)
        if (i % 2 == 0) g.FillRectangle(new SolidBrush(Color.FromArgb(249,249,249)), 0, top+i*rowH, W, rowH);
      foreach (var t in new[]{1.0,3.0,10.0,30.0,100.0,300.0,1000.0}) {
        g.DrawLine(new Pen(Color.FromArgb(234,234,234), 1f*S), X(t), top-6*S, X(t), top + veri.Length*rowH);
        string lb = t < 1000 ? t.ToString("0",ic) : "1000";
        g.DrawString(lb, fk, new SolidBrush(GRI), X(t)-6*S, top + veri.Length*rowH + 3*S); }
      g.DrawLine(new Pen(KOYU, 1.3f*S), X(1), top-6*S, X(1), top + veri.Length*rowH);
      g.DrawString("Reporting odds ratio / Mantel-Haenszel OR  (log scale)", fs, new SolidBrush(KOYU), px0 + 100*S, top + veri.Length*rowH + 14*S);
      g.DrawString("Drug", fb, new SolidBrush(KOYU), 6*S, 24*S);
      g.FillEllipse(new SolidBrush(MAVI), px0+2*S, 26*S, 5*S, 5*S);
      g.DrawString("FAERS (USA, paediatric)", fk, new SolidBrush(KOYU), px0+11*S, 23*S);
      g.FillEllipse(new SolidBrush(TURUNCU), px0+120*S, 26*S, 5*S, 5*S);
      g.DrawString("JADER (Japan)", fk, new SolidBrush(KOYU), px0+129*S, 23*S);
      for (int i = 0; i < veri.Length; i++) { var d = veri[i]; float y = top + i*rowH + rowH/2f;
        var nm = d.sin == "N" ? fb : fk;
        g.DrawString(d.ad, nm, new SolidBrush(d.sin == "N" ? KIRMIZI : KOYU), 6*S, y - 6*S);
        float yA = y - 3.4f*S, yB = y + 3.4f*S;
        g.DrawLine(new Pen(MAVI, 1.3f*S), X(d.fl), yA, X(d.fh), yA);
        g.FillEllipse(new SolidBrush(MAVI), X(d.f)-2.6f*S, yA-2.6f*S, 5.2f*S, 5.2f*S);
        g.DrawLine(new Pen(TURUNCU, 1.3f*S), X(d.jl), yB, X(d.jh), yB);
        g.FillEllipse(new SolidBrush(TURUNCU), X(d.j)-2.6f*S, yB-2.6f*S, 5.2f*S, 5.2f*S); }
      b.Save(sek + @"\sekil3_forest.png", ImageFormat.Png); g.Dispose(); b.Dispose(); }

    return "sekiller yazildi: " + sek + "  (AUC klasik " + aT.ToString("0.000",ic) + ", parmak izi " + aR.ToString("0.000",ic) + ")";
  }
}
