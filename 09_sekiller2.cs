// Makale sekilleri, 2. grup: (1) analiz akis semasi, (2) mitokondriyal mekanizma semasi,
// (3) parmak izi matrisi isi haritasi. System.Drawing (Python/R yok).
using System; using System.IO; using System.Linq; using System.Drawing; using System.Drawing.Text;
using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Collections.Generic; using System.Globalization;
public static class Sekiller2 {
  static CultureInfo ic = CultureInfo.InvariantCulture;
  const int S = 3;
  static Font F(float pt, FontStyle st) { return new Font("Arial", pt * S, st, GraphicsUnit.Pixel); }
  static Graphics G(Bitmap b) { var g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias;
    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Color.White); return g; }
  static readonly Color
    MAVI   = Color.FromArgb( 31, 97,164), MAVIA = Color.FromArgb(226,238,249),
    TURUNCU= Color.FromArgb(205, 92, 24), TURA  = Color.FromArgb(252,235,222),
    YESIL  = Color.FromArgb( 26,124, 92), YESA  = Color.FromArgb(226,243,236),
    MOR    = Color.FromArgb(118, 70,150), MORA  = Color.FromArgb(240,233,247),
    KIRMIZI= Color.FromArgb(178, 34, 52), KIRA  = Color.FromArgb(252,230,232),
    KOYU   = Color.FromArgb( 38, 38, 38), GRI   = Color.FromArgb(125,125,125),
    ACIK   = Color.FromArgb(214,214,214), CKGRI = Color.FromArgb(246,246,246);

  static GraphicsPath Yuvarlak(float x, float y, float w, float h, float r) {
    var p = new GraphicsPath(); if (r * 2 > h) r = h / 2; if (r * 2 > w) r = w / 2;
    p.AddArc(x, y, 2*r, 2*r, 180, 90);           p.AddArc(x+w-2*r, y, 2*r, 2*r, 270, 90);
    p.AddArc(x+w-2*r, y+h-2*r, 2*r, 2*r, 0, 90); p.AddArc(x, y+h-2*r, 2*r, 2*r, 90, 90);
    p.CloseFigure(); return p; }
  static void Kutu(Graphics g, float x, float y, float w, float h, float r, Color dolgu, Color cizgi, float kal) {
    using (var p = Yuvarlak(x, y, w, h, r)) { g.FillPath(new SolidBrush(dolgu), p);
      if (kal > 0) g.DrawPath(new Pen(cizgi, kal * S), p); } }
  static void Yazi(Graphics g, string s, Font f, Color c, float cx, float y) {
    var sz = g.MeasureString(s, f); g.DrawString(s, f, new SolidBrush(c), cx - sz.Width/2, y); }
  static void YaziSol(Graphics g, string s, Font f, Color c, float x, float y) {
    g.DrawString(s, f, new SolidBrush(c), x, y); }
  static void Ok(Graphics g, float x1, float y1, float x2, float y2, Color c, float kal, float bas) {
    var pen = new Pen(c, kal * S); pen.EndCap = LineCap.Custom;
    pen.CustomEndCap = new AdjustableArrowCap(bas, bas * 1.1f, true);
    g.DrawLine(pen, x1, y1, x2, y2); }

  // ======================= 1. AKIS SEMASI =======================
  static void Akis(string sek) {
    int W = 640*S, H = 300*S; var b = new Bitmap(W, H); var g = G(b);
    var fb  = F(9.5f, FontStyle.Bold);   var fh = F(8.0f, FontStyle.Bold);
    var ft  = F(7.3f, FontStyle.Regular); var fs = F(6.6f, FontStyle.Regular);
    var fbs = F(6.8f, FontStyle.Bold);
    float pw = 190*S, ph = 212*S, y0 = 30*S;
    float[] px = { 12*S, 225*S, 438*S };
    Color[] arka = { MAVIA, TURA, YESA }; Color[] kenar = { MAVI, TURUNCU, YESIL };
    string[] baslik = { "1.  DATA", "2.  PRE-REGISTERED SCREEN", "3.  FINGERPRINT MODEL" };

    for (int i = 0; i < 3; i++) {
      Kutu(g, px[i], y0, pw, ph, 7*S, arka[i], kenar[i], 1.1f);
      Kutu(g, px[i], y0, pw, 15*S, 7*S, kenar[i], kenar[i], 0);
      g.FillRectangle(new SolidBrush(kenar[i]), px[i], y0+8*S, pw, 7*S);
      Yazi(g, baslik[i], fh, Color.White, px[i]+pw/2, y0+3.2f*S);
    }
    // --- sutun 1
    string[,] d1 = { {"FAERS  (USA)","385,949 paediatric cases","49 quarters, 2014Q3-2026Q3"},
                     {"JADER  (Japan)","1,072,352 cases","independent system"},
                     {"Canada Vigilance","32,774 cases","38 Tier-1 reports: underpowered"} };
    for (int i = 0; i < 3; i++) { float y = y0+24*S + i*42*S;
      Kutu(g, px[0]+9*S, y, pw-18*S, 34*S, 4*S, Color.White, MAVI, 0.9f);
      YaziSol(g, d1[i,0], fbs, MAVI,  px[0]+15*S, y+3.5f*S);
      YaziSol(g, d1[i,1], ft,  KOYU,  px[0]+15*S, y+12.5f*S);
      YaziSol(g, d1[i,2], fs,  GRI,   px[0]+15*S, y+22*S); }
    Kutu(g, px[0]+9*S, y0+152*S, pw-18*S, 50*S, 4*S, Color.White, ACIK, 0.9f);
    YaziSol(g, "Inclusion", fbs, KOYU, px[0]+15*S, y0+155*S);
    string[] inc = { "age < 18 years", "suspect drugs only (PS / SS)", "active ingredient, not brand",
                     "deleted + superseded removed", "10,058 duplicates collapsed" };
    for (int i = 0; i < inc.Length; i++) {
      g.FillEllipse(new SolidBrush(MAVI), px[0]+16*S, y0+166*S+i*7.2f*S+2*S, 2.4f*S, 2.4f*S);
      YaziSol(g, inc[i], fs, KOYU, px[0]+21*S, y0+165*S+i*7.2f*S); }

    // --- sutun 2
    Kutu(g, px[1]+9*S, y0+24*S, pw-18*S, 30*S, 4*S, Color.White, TURUNCU, 0.9f);
    YaziSol(g, "2 x 2 table per ingredient", fbs, TURUNCU, px[1]+15*S, y0+27*S);
    YaziSol(g, "ROR [95% CI]  |  PRR + Yates chi2", ft, KOYU, px[1]+15*S, y0+36*S);
    YaziSol(g, "IC and IC025 (Bayesian)", ft, KOYU, px[1]+15*S, y0+44.5f*S);
    Ok(g, px[1]+pw/2, y0+56*S, px[1]+pw/2, y0+63*S, TURUNCU, 1.1f, 3.4f);
    Kutu(g, px[1]+9*S, y0+64*S, pw-18*S, 62*S, 4*S, Color.FromArgb(255,249,243), TURUNCU, 0.9f);
    YaziSol(g, "FOUR STOPPING RULES  (written first)", fbs, TURUNCU, px[1]+15*S, y0+67*S);
    string[,] kural = { {"1  Power",      ">= 150 Tier-1 cases",  "688"},
                        {"2  Triviality", ">= 5 unlisted drugs",  "51"},
                        {"3  Robustness", ">= 1 survives control","29/51"},
                        {"4  Specificity","Tier 1 > Tier 3",      "67/70"} };
    for (int i = 0; i < 4; i++) { float y = y0+77*S + i*11.5f*S;
      YaziSol(g, kural[i,0], fbs, KOYU, px[1]+15*S, y);
      YaziSol(g, kural[i,1], fs, GRI, px[1]+56*S, y+0.6f*S);
      Kutu(g, px[1]+pw-42*S, y-0.5f*S, 21*S, 9*S, 2.5f*S, YESIL, YESIL, 0);
      Yazi(g, kural[i,2], fs, Color.White, px[1]+pw-31.5f*S, y+1.0f*S);
      YaziSol(g, "PASS", fbs, YESIL, px[1]+pw-18*S, y+0.4f*S); }
    Ok(g, px[1]+pw/2, y0+128*S, px[1]+pw/2, y0+135*S, TURUNCU, 1.1f, 3.4f);
    Kutu(g, px[1]+9*S, y0+136*S, pw-18*S, 30*S, 4*S, Color.White, TURUNCU, 0.9f);
    YaziSol(g, "Confounding control", fbs, TURUNCU, px[1]+15*S, y0+139*S);
    YaziSol(g, "Mantel-Haenszel, stratified on", ft, KOYU, px[1]+15*S, y0+148*S);
    YaziSol(g, "24 critical-illness terms (RBG variance)", fs, KOYU, px[1]+15*S, y0+156.5f*S);
    Ok(g, px[1]+pw/2, y0+168*S, px[1]+pw/2, y0+175*S, TURUNCU, 1.1f, 3.4f);
    Kutu(g, px[1]+9*S, y0+176*S, pw-18*S, 26*S, 4*S, Color.White, TURUNCU, 0.9f);
    YaziSol(g, "Cross-national replication", fbs, TURUNCU, px[1]+15*S, y0+179*S);
    YaziSol(g, "signal must reappear in JADER", ft, KOYU, px[1]+15*S, y0+188*S);

    // --- sutun 3
    string[,] d3 = { {"35-term mitochondrial panel","Tier 1 + Tier 2 organ signatures"},
                     {"IC vector per drug","log2((a+0.5)/(E+0.5)),  >= 80 cases"},
                     {"Standardise across drugs","z-score: rare terms not buried"},
                     {"Penalised logistic (ridge)","learns the toxin profile; lambda = 0.05"},
                     {"Leave-one-out evaluation","pre-registered reference toxins"} };
    for (int i = 0; i < 5; i++) { float y = y0+24*S + i*27*S;
      Kutu(g, px[2]+9*S, y, pw-18*S, 22*S, 4*S, Color.White, YESIL, 0.9f);
      Kutu(g, px[2]+9*S, y, 3.2f*S, 22*S, 1.6f*S, YESIL, YESIL, 0);
      YaziSol(g, d3[i,0], fbs, YESIL, px[2]+16*S, y+3*S);
      YaziSol(g, d3[i,1], fs, KOYU, px[2]+16*S, y+12*S);
      if (i < 4) Ok(g, px[2]+pw/2, y+22*S, px[2]+pw/2, y+26*S, YESIL, 1.0f, 3.2f); }
    Kutu(g, px[2]+9*S, y0+162*S, pw-18*S, 40*S, 4*S, Color.FromArgb(240,248,244), YESIL, 0.9f);
    YaziSol(g, "Report count is NOT a feature", fbs, KIRMIZI, px[2]+15*S, y0+166*S);
    YaziSol(g, "Reference toxins are old, heavily", fs, KOYU, px[2]+15*S, y0+176*S);
    YaziSol(g, "reported drugs. The model must not", fs, KOYU, px[2]+15*S, y0+184*S);
    YaziSol(g, "learn \"often reported = toxic\".", fs, KOYU, px[2]+15*S, y0+192*S);

    // paneller arasi oklar
    Ok(g, px[0]+pw+2*S, y0+ph/2, px[1]-3*S, y0+ph/2, GRI, 1.6f, 3.6f);
    Ok(g, px[1]+pw+2*S, y0+ph/2, px[2]-3*S, y0+ph/2, GRI, 1.6f, 3.6f);

    // alt sonuc bandi
    float by = y0+ph+10*S;
    Kutu(g, 12*S, by, W-24*S, 36*S, 5*S, CKGRI, ACIK, 1.0f);
    YaziSol(g, "RESULT", fh, KOYU, 20*S, by+4*S);
    string[,] son = { {"70","drugs signal"}, {"51","not on the toxin list"}, {"29","survive every control"},
                      {"0.619 -> 0.759","AUC, lactate only -> fingerprint"}, {"2 countries","beta2 agonist replicates"} };
    float sx = 78*S;
    for (int i = 0; i < 5; i++) { float w = (W-100*S)/5f;
      YaziSol(g, son[i,0], fb, i >= 3 ? KIRMIZI : MAVI, sx + i*w, by+4*S);
      YaziSol(g, son[i,1], fs, KOYU, sx + i*w, by+19*S);
      if (i > 0) g.DrawLine(new Pen(ACIK, 1f*S), sx + i*w - 7*S, by+5*S, sx + i*w - 7*S, by+30*S); }
    b.Save(sek + @"\sekil_akis.png", ImageFormat.Png); g.Dispose(); b.Dispose();
  }

  // ======================= 2. MEKANIZMA SEMASI =======================
  static void Mekanizma(string sek) {
    int W = 640*S, H = 330*S; var b = new Bitmap(W, H); var g = G(b);
    var fb = F(8.6f, FontStyle.Bold); var fh = F(7.6f, FontStyle.Bold);
    var ft = F(6.9f, FontStyle.Regular); var fs = F(6.2f, FontStyle.Regular);
    var fi = F(6.4f, FontStyle.Italic);

    // ---------- (a) butun mitokondri ----------
    YaziSol(g, "(a)", fb, KOYU, 8*S, 6*S);
    YaziSol(g, "mtDNA maintenance and mitochondrial translation", fh, KOYU, 22*S, 6.5f*S);
    float ox = 24*S, oy = 30*S, ow = 240*S, oh = 150*S;
    // dis zar
    g.FillEllipse(new SolidBrush(Color.FromArgb(252,241,228)), ox, oy, ow, oh);
    g.DrawEllipse(new Pen(TURUNCU, 1.6f*S), ox, oy, ow, oh);
    // ic zar + kristalar
    float ix = ox+9*S, iy = oy+9*S, iw = ow-18*S, ih = oh-18*S;
    g.FillEllipse(new SolidBrush(Color.FromArgb(246,224,201)), ix, iy, iw, ih);
    g.DrawEllipse(new Pen(TURUNCU, 1.2f*S), ix, iy, iw, ih);
    var kl = new Region(new RectangleF(ix, iy, iw, ih));
    using (var el = new GraphicsPath()) { el.AddEllipse(ix, iy, iw, ih);
      g.SetClip(new Region(el), CombineMode.Replace);
      for (int i = 0; i < 6; i++) { float cx = ix + 16*S + i*34*S; bool ust = i % 2 == 0;
        float cy = ust ? iy : iy + ih - 48*S;
        using (var p = Yuvarlak(cx, cy, 15*S, 48*S, 7*S)) {
          g.FillPath(new SolidBrush(Color.FromArgb(252,241,228)), p);
          g.DrawPath(new Pen(Color.FromArgb(222,176,134), 1.1f*S), p); } }
      g.ResetClip(); }
    // matriks icerigi: mtDNA ve mitoribozom
    float mx = ix + iw*0.42f, my = iy + ih*0.47f;
    g.DrawEllipse(new Pen(MOR, 2.0f*S), mx-13*S, my-10*S, 26*S, 20*S);
    for (int i = 0; i < 10; i++) { double a = i*Math.PI/5;
      g.FillEllipse(new SolidBrush(MOR), (float)(mx+13*S*Math.Cos(a))-1.2f*S, (float)(my+10*S*Math.Sin(a))-1.2f*S, 2.4f*S, 2.4f*S); }
    YaziSol(g, "mtDNA", fs, MOR, mx+16*S, my-3*S);
    float rx = ix + iw*0.75f, ry = iy + ih*0.42f;
    g.FillEllipse(new SolidBrush(YESIL), rx-11*S, ry-9*S, 22*S, 11*S);
    g.FillEllipse(new SolidBrush(Color.FromArgb(120,190,165)), rx-9*S, ry+1*S, 18*S, 8*S);
    YaziSol(g, "mitoribosome", fs, YESIL, rx+14*S, ry+10*S);
    // ilac oklari
    Kutu(g, 8*S, 192*S, 118*S, 34*S, 3.5f*S, MORA, MOR, 0.9f);
    YaziSol(g, "NRTIs", fh, MOR, 13*S, 194.5f*S);
    YaziSol(g, "zidovudine, stavudine,", fs, KOYU, 13*S, 204*S);
    YaziSol(g, "didanosine, lamivudine", fs, KOYU, 13*S, 212*S);
    YaziSol(g, "inhibit POLG -> mtDNA depletion", fi, MOR, 13*S, 219*S);
    Ok(g, 60*S, 192*S, mx-11*S, my+8*S, MOR, 1.4f, 3.6f);
    Kutu(g, 138*S, 192*S, 126*S, 34*S, 3.5f*S, YESA, YESIL, 0.9f);
    YaziSol(g, "Mitoribosome inhibitors", fh, YESIL, 143*S, 194.5f*S);
    YaziSol(g, "linezolid, aminoglycosides,", fs, KOYU, 143*S, 204*S);
    YaziSol(g, "tetracyclines, chloramphenicol", fs, KOYU, 143*S, 212*S);
    YaziSol(g, "block mitochondrial translation", fi, YESIL, 143*S, 219*S);
    Ok(g, 200*S, 192*S, rx+2*S, ry+12*S, YESIL, 1.4f, 3.6f);
    // beta-oksidasyon
    Kutu(g, 52*S, 42*S, 86*S, 22*S, 3.5f*S, KIRA, KIRMIZI, 0.9f);
    YaziSol(g, "Valproate", fh, KIRMIZI, 57*S, 44*S);
    YaziSol(g, "beta-oxidation; lethal in POLG", fs, KOYU, 57*S, 53.5f*S);
    Ok(g, 110*S, 64*S, 132*S, 84*S, KIRMIZI, 1.3f, 3.4f);

    // ---------- (b) ic zar seridi ----------
    YaziSol(g, "(b)", fb, KOYU, 292*S, 6*S);
    YaziSol(g, "Respiratory chain and cytosolic lactate overflow", fh, KOYU, 306*S, 6.5f*S);
    float zx = 300*S, zy = 96*S, zw = 250*S, zh = 26*S;
    g.FillRectangle(new SolidBrush(Color.FromArgb(249,234,214)), zx, zy, zw, zh);
    g.DrawLine(new Pen(TURUNCU, 1.4f*S), zx, zy, zx+zw, zy);
    g.DrawLine(new Pen(TURUNCU, 1.4f*S), zx, zy+zh, zx+zw, zy+zh);
    YaziSol(g, "intermembrane space", fs, GRI, zx+zw-60*S, zy-9*S);
    YaziSol(g, "matrix", fs, GRI, zx+2*S, zy+zh+2*S);
    string[] kom = { "I", "II", "III", "IV", "V" };
    Color[] kcol = { MAVI, Color.FromArgb(90,140,90), MOR, KIRMIZI, Color.FromArgb(190,140,30) };
    float kw = 30*S; float gap = (zw - 5*kw) / 6f;
    var kx = new float[5];
    for (int i = 0; i < 5; i++) { kx[i] = zx + gap + i*(kw+gap);
      Kutu(g, kx[i], zy-5*S, kw, zh+10*S, 4*S, kcol[i], kcol[i], 0);
      Yazi(g, kom[i], fh, Color.White, kx[i]+kw/2, zy+zh/2-5*S); }
    // CoQ ve cyt c
    g.FillEllipse(new SolidBrush(Color.FromArgb(235,200,120)), kx[1]+kw+gap/2-5*S, zy+6*S, 10*S, 10*S);
    Yazi(g, "Q", fs, KOYU, kx[1]+kw+gap/2, zy+7.5f*S);
    g.FillEllipse(new SolidBrush(Color.FromArgb(220,160,160)), kx[2]+kw+gap/2-5*S, zy-9*S, 10*S, 10*S);
    Yazi(g, "c", fs, KOYU, kx[2]+kw+gap/2, zy-7.5f*S);
    // ilaclar (b)
    Kutu(g, 292*S, 36*S, 96*S, 30*S, 3.5f*S, MAVIA, MAVI, 0.9f);
    YaziSol(g, "Biguanides, imeglimin", fh, MAVI, 297*S, 38*S);
    YaziSol(g, "metformin, buformin", fs, KOYU, 297*S, 47.5f*S);
    YaziSol(g, "complex I inhibition", fi, MAVI, 297*S, 56*S);
    Ok(g, 330*S, 66*S, kx[0]+kw/2, zy-8*S, MAVI, 1.3f, 3.4f);
    Kutu(g, 400*S, 36*S, 70*S, 30*S, 3.5f*S, Color.FromArgb(252,245,228), Color.FromArgb(190,140,30), 0.9f);
    YaziSol(g, "Propofol", fh, Color.FromArgb(160,115,20), 405*S, 38*S);
    YaziSol(g, "coenzyme Q site;", fs, KOYU, 405*S, 47.5f*S);
    YaziSol(g, "complex II+III flow", fi, Color.FromArgb(160,115,20), 405*S, 56*S);
    Ok(g, 430*S, 66*S, kx[1]+kw+gap/2, zy+4*S, Color.FromArgb(190,140,30), 1.3f, 3.4f);
    Kutu(g, 482*S, 36*S, 70*S, 30*S, 3.5f*S, KIRA, KIRMIZI, 0.9f);
    YaziSol(g, "Nitroprusside", fh, KIRMIZI, 487*S, 38*S);
    YaziSol(g, "cyanide blocks", fs, KOYU, 487*S, 47.5f*S);
    YaziSol(g, "cytochrome c oxidase", fi, KIRMIZI, 487*S, 56*S);
    Ok(g, 512*S, 66*S, kx[3]+kw/2, zy-8*S, KIRMIZI, 1.3f, 3.4f);
    Kutu(g, 292*S, 134*S, 96*S, 26*S, 3.5f*S, Color.FromArgb(250,238,242), Color.FromArgb(170,80,110), 0.9f);
    YaziSol(g, "Anthracyclines", fh, Color.FromArgb(170,80,110), 297*S, 136*S);
    YaziSol(g, "cardiolipin binding, ROS;", fs, KOYU, 297*S, 145*S);
    YaziSol(g, "cardiomyopathy", fi, Color.FromArgb(170,80,110), 297*S, 152.5f*S);
    Ok(g, 340*S, 134*S, kx[2]+kw/2, zy+zh+6*S, Color.FromArgb(170,80,110), 1.3f, 3.4f);

    // sitozol: beta2 agonist yolu
    float cy2 = 182*S;
    Kutu(g, 292*S, cy2, 260*S, 54*S, 4*S, Color.FromArgb(240,246,252), MAVI, 1.0f);
    YaziSol(g, "CYTOSOL  -  the non-mitochondrial route to lactate", fh, MAVI, 298*S, cy2+3*S);
    Kutu(g, 298*S, cy2+14*S, 56*S, 17*S, 3*S, Color.White, MAVI, 0.8f);
    Yazi(g, "beta2 agonist", fs, KOYU, 326*S, cy2+16.5f*S);
    Yazi(g, "salbutamol", fs, GRI, 326*S, cy2+23.5f*S);
    Ok(g, 356*S, cy2+22*S, 372*S, cy2+22*S, MAVI, 1.2f, 3.2f);
    Kutu(g, 374*S, cy2+14*S, 56*S, 17*S, 3*S, Color.White, MAVI, 0.8f);
    Yazi(g, "Na/K-ATPase,", fs, KOYU, 402*S, cy2+16.5f*S);
    Yazi(g, "glycogenolysis", fs, KOYU, 402*S, cy2+23.5f*S);
    Ok(g, 432*S, cy2+22*S, 448*S, cy2+22*S, MAVI, 1.2f, 3.2f);
    Kutu(g, 450*S, cy2+14*S, 56*S, 17*S, 3*S, Color.White, MAVI, 0.8f);
    Yazi(g, "aerobic", fs, KOYU, 478*S, cy2+16.5f*S);
    Yazi(g, "glycolysis", fs, KOYU, 478*S, cy2+23.5f*S);
    Ok(g, 508*S, cy2+22*S, 522*S, cy2+22*S, MAVI, 1.2f, 3.2f);
    Kutu(g, 512*S, cy2+13*S, 34*S, 19*S, 3*S, MAVI, MAVI, 0);
    Yazi(g, "pyruvate", fs, Color.White, 529*S, cy2+15*S);
    Yazi(g, "overflow", fs, Color.White, 529*S, cy2+22.5f*S);
    YaziSol(g, "pyruvate production exceeds mitochondrial oxidative capacity: lactate rises with intact mitochondria", fi, MAVI, 298*S, cy2+36*S);
    YaziSol(g, "this is why lactate alone is a poor test, and why the panel is needed", fs, KIRMIZI, 298*S, cy2+44*S);

    // ---------- ortak sonuc bandi ----------
    float sy = 248*S;
    Kutu(g, 8*S, sy, W-16*S, 44*S, 5*S, CKGRI, ACIK, 1.0f);
    YaziSol(g, "SHARED CLINICAL SIGNATURE  -  the 35-term panel the model reads", fh, KOYU, 16*S, sy+4*S);
    string[,] sig = { {"lactic acidosis","hyperlactacidaemia"}, {"myopathy","rhabdomyolysis"},
                      {"hepatic steatosis","steatohepatitis, failure"}, {"ototoxicity","hypoacusis, deafness"},
                      {"cardiomyopathy","cardiac failure"}, {"Fanconi syndrome","renal tubular acidosis"},
                      {"optic neuropathy","optic atrophy"}, {"lipoatrophy","lipodystrophy"} };
    for (int i = 0; i < 8; i++) { float x = 14*S + i*77*S;
      Kutu(g, x, sy+18*S, 4*S, 20*S, 2*S, i < 2 ? KIRMIZI : MAVI, KOYU, 0);
      YaziSol(g, sig[i,0], fs, KOYU, x+7*S, sy+19*S);
      YaziSol(g, sig[i,1], fs, GRI,  x+7*S, sy+27*S); }
    Kutu(g, W-150*S, sy+4.5f*S, 4*S, 7*S, 2*S, KIRMIZI, KOYU, 0);
    YaziSol(g, "Tier 1 (specific)", fs, KIRMIZI, W-143*S, sy+5*S);
    Kutu(g, W-92*S, sy+4.5f*S, 4*S, 7*S, 2*S, MAVI, KOYU, 0);
    YaziSol(g, "Tier 2 (organ signatures)", fs, MAVI, W-85*S, sy+5*S);
    b.Save(sek + @"\sekil_mekanizma.png", ImageFormat.Png); g.Dispose(); b.Dispose();
  }

  // ======================= 3. ISI HARITASI =======================
  static readonly string[] PANEL = {
    "Lactic acidosis","Hyperlactacidaemia","Blood lactic acid increased","Mitochondrial toxicity","Mitochondrial cytopathy",
    "Mitochondrial myopathy","Mitochondrial encephalomyopathy","Mitochondrial enzyme deficiency","Mitochondrial DNA mutation",
    "Hepatic steatosis","Steatohepatitis","Hepatic failure","Hepatotoxicity","Rhabdomyolysis","Myopathy","Myopathy toxic",
    "Myoglobinuria","Blood creatine phosphokinase increased","Optic neuropathy","Optic atrophy","Neuropathy peripheral",
    "Polyneuropathy","Deafness neurosensory","Ototoxicity","Hypoacusis","Fanconi syndrome","Fanconi syndrome acquired",
    "Renal tubular acidosis","Lipoatrophy","Lipodystrophy acquired","Cardiomyopathy","Pancreatitis acute","Muscular weakness",
    "Hypoglycaemia","Seizure" };
  const int ENAZ_VAKA = 80;

  static Color Renk(double z) { // sapmali: turuncu(-) beyaz mavi(+)
    double t = Math.Max(-1, Math.Min(1, z / 2.5));
    if (t >= 0) return Color.FromArgb((int)(255-224*t), (int)(255-158*t), (int)(255-91*t));
    return Color.FromArgb((int)(255-50*-t), (int)(255-115*-t), (int)(255-200*-t)); }

  static void Isi(string kok, string sek) {
    string temiz = Path.GetFullPath(Path.Combine(kok, @"..\veri\temiz"));
    var vakaPT = new Dictionary<string, List<string>>();
    foreach (var l in File.ReadLines(temiz + @"\reaksiyon.tsv").Skip(1)) {
      int i = l.IndexOf('\t'); if (i < 0) continue; string id = l.Substring(0, i), pt = l.Substring(i+1);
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
    int NF = PANEL.Length;
    var ad = new List<string>(); var X = new List<double[]>();
    foreach (var kv in ilacVaka) { if (kv.Value.Count < ENAZ_VAKA) continue;
      var v = new double[NF]; var kume = new HashSet<string>(kv.Value);
      for (int i = 0; i < NF; i++) { double a = kume.Count(x => terimVaka[PANEL[i]].Contains(x));
        double bek = (double)kv.Value.Count * terimN[i] / N; v[i] = Math.Log((a+0.5)/(bek+0.5), 2); }
      ad.Add(kv.Key); X.Add(v); }
    for (int i = 0; i < NF; i++) { double m = X.Average(v => v[i]);
      double sd = Math.Sqrt(X.Average(v => (v[i]-m)*(v[i]-m))); if (sd < 1e-9) sd = 1;
      foreach (var v in X) v[i] = (v[i]-m)/sd; }
    var idx = ad.Select((a, i) => new { a, i }).ToDictionary(z => z.a, z => z.i);

    // hangi ilaclar gosterilecek: skora gore
    var skor = new Dictionary<string, double>(); var refMi = new Dictionary<string, bool>();
    foreach (var l in File.ReadLines(kok + @"\sonuclar\benchmark_veri.tsv").Skip(1)) {
      var c = l.Split('\t'); if (c.Length < 5) continue;
      skor[c[0]] = double.Parse(c[4], ic); refMi[c[0]] = c[2] == "1"; }
    var refler = skor.Where(z => refMi[z.Key]).OrderByDescending(z => z.Value).Take(12).Select(z => z.Key).ToList();
    var yeni   = skor.Where(z => !refMi[z.Key]).OrderByDescending(z => z.Value).Take(12).Select(z => z.Key).ToList();
    var satir = new List<string>(); satir.AddRange(refler); satir.AddRange(yeni);
    satir = satir.Where(s => idx.ContainsKey(s)).ToList();

    int cw = 11*S, ch = 11*S, lab = 118*S, top = 92*S;
    int W = lab + NF*cw + 34*S, H = top + satir.Count*ch + 26*S;
    var b = new Bitmap(W, H); var g = G(b);
    var fs = F(6.3f, FontStyle.Regular); var fb = F(7.0f, FontStyle.Bold); var fh = F(7.6f, FontStyle.Bold);
    // sutun basliklari (dik)
    for (int j = 0; j < NF; j++) { string t = PANEL[j]; if (t.Length > 28) t = t.Substring(0, 27) + ".";
      g.TranslateTransform(lab + j*cw + cw*0.78f, top - 3*S); g.RotateTransform(-90);
      g.DrawString(t, fs, new SolidBrush(j < 9 ? KIRMIZI : KOYU), 0, 0); g.ResetTransform(); }
    // hucreler
    for (int r = 0; r < satir.Count; r++) { var v = X[idx[satir[r]]];
      for (int j = 0; j < NF; j++) {
        g.FillRectangle(new SolidBrush(Renk(v[j])), lab + j*cw, top + r*ch, cw-1.2f*S, ch-1.2f*S); }
      string nm = satir[r]; if (nm.Length > 24) nm = nm.Substring(0, 23) + ".";
      nm = nm.Substring(0,1) + nm.Substring(1).ToLowerInvariant();
      var sz = g.MeasureString(nm, fs);
      bool rf = refMi[satir[r]];
      g.DrawString(nm, fs, new SolidBrush(KOYU), lab - 8*S - sz.Width, top + r*ch + 1.4f*S);
      g.FillRectangle(new SolidBrush(rf ? GRI : KIRMIZI), lab - 5*S, top + r*ch, 2.6f*S, ch-1.2f*S); }
    // grup etiketleri
    g.TranslateTransform(8*S, top + refler.Count*ch - 4*S); g.RotateTransform(-90);
    g.DrawString("reference toxins", fb, new SolidBrush(GRI), 0, 0); g.ResetTransform();
    g.TranslateTransform(8*S, top + satir.Count*ch - 4*S); g.RotateTransform(-90);
    g.DrawString("highest-scoring novel", fb, new SolidBrush(KIRMIZI), 0, 0); g.ResetTransform();
    g.DrawLine(new Pen(KOYU, 1.2f*S), lab - 7*S, top + refler.Count*ch - 0.6f*S, lab + NF*cw, top + refler.Count*ch - 0.6f*S);
    float ly = top + satir.Count*ch + 10*S;
    g.FillRectangle(new SolidBrush(KIRMIZI), 30*S, ly+1*S, 7*S, 7*S);
    YaziSol(g, "Tier 1: specific mitochondrial terms (9)", fb, KIRMIZI, 41*S, ly);
    g.FillRectangle(new SolidBrush(KOYU), 190*S, ly+1*S, 7*S, 7*S);
    YaziSol(g, "Tier 2: organ signatures (26)", fb, KOYU, 201*S, ly);
    g.FillRectangle(new SolidBrush(GRI), 330*S, ly+1*S, 3*S, 7*S);
    YaziSol(g, "pre-registered reference toxin", fs, KOYU, 337*S, ly+0.4f*S);
    g.FillRectangle(new SolidBrush(KIRMIZI), 450*S, ly+1*S, 3*S, 7*S);
    YaziSol(g, "not on that list", fs, KOYU, 457*S, ly+0.4f*S);
    // renk cubugu
    float cbx = lab + NF*cw + 6*S, cby = top + 6*S;
    for (int i = 0; i <= 60; i++) { double z = 2.5 - 5.0*i/60.0;
      g.FillRectangle(new SolidBrush(Renk(z)), cbx, cby + i*1.6f*S, 9*S, 1.8f*S); }
    g.DrawRectangle(new Pen(ACIK, 1f*S), cbx, cby, 9*S, 60*1.6f*S);
    YaziSol(g, "+2.5", fs, KOYU, cbx + 11*S, cby - 1*S);
    YaziSol(g, "0", fs, KOYU, cbx + 11*S, cby + 47*S);
    YaziSol(g, "-2.5", fs, KOYU, cbx + 11*S, cby + 93*S);
    g.TranslateTransform(cbx + 30*S, cby + 86*S); g.RotateTransform(-90);
    g.DrawString("standardised IC", fs, new SolidBrush(KOYU), 0, 0); g.ResetTransform();
    b.Save(sek + @"\sekil_isi.png", ImageFormat.Png); g.Dispose(); b.Dispose();
  }

  public static string Uret(string kok) {
    var sek = kok + @"\makale\overleaf\sekiller"; Directory.CreateDirectory(sek);
    Akis(sek); Mekanizma(sek); Isi(kok, sek);
    return "3 sekil yazildi: " + sek;
  }
}
