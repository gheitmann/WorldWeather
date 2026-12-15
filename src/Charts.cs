using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using MediaPortal.Configuration;

namespace WorldWeather
{
  /// <summary>Erzeugt die Chart-PNGs (Tages-/Stunden-/Historien-Temperatur) im Thumbs-Ordner.</summary>
  public static class Charts
  {
    public static string Theme = "dark";

    public static string Dir
    {
      get
      {
        string root;
        try { root = Config.GetFolder(Config.Dir.Thumbs); }
        catch (Exception) { root = Path.GetTempPath(); }
        return Path.Combine(root, "WorldWeather");
      }
    }

    public static string DayChart(WeatherSnapshot snap, WeatherLocation loc)
    {
      if (snap.Days.Count == 0) return "";
      int n = snap.Days.Count;
      var labels = new string[n];
      var hi = new double[n];
      var lo = new double[n];
      for (int i = 0; i < n; i++)
      {
        labels[i] = snap.Days[i].Date.ToString("ddd", CultureInfo.InvariantCulture);
        hi[i] = snap.Days[i].TempMax;
        lo[i] = snap.Days[i].TempMin;
      }
      return LineChart("chart-day.png", labels, hi, lo, "°C", "°C");
    }

    public static string HourChart(WeatherSnapshot snap, WeatherLocation loc)
    {
      if (snap.Hours.Count == 0) return "";
      int n = snap.Hours.Count;
      var labels = new string[n];
      var t = new double[n];
      for (int i = 0; i < n; i++)
      {
        labels[i] = snap.Hours[i].Time.ToString("HH", CultureInfo.InvariantCulture);
        t[i] = snap.Hours[i].Temperature;
      }
      return LineChart("chart-hour.png", labels, t, null, "°C", "°C");
    }

    public static string HistoryChart(string file, string[] labels, double[] s1, string unit)
    {
      return LineChart(file, labels, s1, null, unit, unit);
    }

    public static string HistoryChart(string file, string[] labels, double[] max, double[] min, string unit)
    {
      return LineChart(file, labels, max, min, unit, unit);
    }

    public static string LineChart(string fileName, string[] labels, double[] s1, double[] s2, string unit, string legendUnit = "")
    {
      try
      {
        int count = labels.Length;
        if (count == 0) return "";
        double mn = double.MaxValue, mx = double.MinValue;
        for (int i = 0; i < count; i++)
        {
          if (!double.IsNaN(s1[i])) { mn = Math.Min(mn, s1[i]); mx = Math.Max(mx, s1[i]); }
          if (s2 != null && !double.IsNaN(s2[i])) { mn = Math.Min(mn, s2[i]); mx = Math.Max(mx, s2[i]); }
        }
        if (mn == double.MaxValue) return "";
        if (Math.Abs(mx - mn) < 1.0) { mx += 1; mn -= 1; }
        int w = Math.Max(360, 36 + count * 44);
        const int h = 200;
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
          g.SmoothingMode = SmoothingMode.AntiAlias;
          g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
          g.Clear(Color.Transparent);
          const int left = 40, top = 16, right = 14, bottom = 26;
          int pw = w - left - right, ph = h - top - bottom;
          bool light = string.Equals(Theme, "light", StringComparison.OrdinalIgnoreCase);
          using (var grid = new Pen(light ? Color.FromArgb(60, 0, 0, 0) : Color.FromArgb(70, 255, 255, 255), 1f))
          using (var axis = new Pen(light ? Color.FromArgb(140, 0, 0, 0) : Color.FromArgb(160, 255, 255, 255), 1f))
          using (var font = new Font("Segoe UI", 8f))
          using (var brush = new SolidBrush(light ? Color.FromArgb(220, 0, 0, 0) : Color.FromArgb(230, 255, 255, 255)))
          {
            for (int r = 0; r <= 3; r++)
            {
              float y = top + ph * r / 3f;
              g.DrawLine(grid, left, y, left + pw, y);
              double val = mx - (mx - mn) * r / 3.0;
              g.DrawString(Math.Round(val).ToString("0", CultureInfo.InvariantCulture) + unit, font, brush, 2, y - 7);
            }
            g.DrawLine(axis, left, top + ph, left + pw, top + ph);
            float step = count > 1 ? pw / (float)(count - 1) : 0;
            for (int i = 0; i < count; i++)
            {
              float x = count > 1 ? left + step * i : left + pw / 2f;
              string lbl = labels[i];
              SizeF sz = g.MeasureString(lbl, font);
              g.DrawString(lbl, font, brush, x - sz.Width / 2f, top + ph + 5);
            }
            DrawSeries(g, s1, mn, mx, left, top, pw, ph, light ? Color.FromArgb(255, 190, 60, 0) : Color.FromArgb(255, 255, 170, 40));
            if (s2 != null) DrawSeries(g, s2, mn, mx, left, top, pw, ph, light ? Color.FromArgb(255, 0, 90, 200) : Color.FromArgb(255, 90, 180, 255));
          }
          Directory.CreateDirectory(Dir);
          string path = Path.Combine(Dir, fileName);
          bmp.Save(path, ImageFormat.Png);
          return path;
        }
      }
      catch (Exception ex)
      {
        MediaPortal.GUI.Library.Log.Error("WorldWeather: chart {0} failed: {1}", fileName, ex.Message);
        return "";
      }
    }

    private static void DrawSeries(Graphics g, double[] s, double mn, double mx, int left, int top, int pw, int ph, Color color)
    {
      int count = s.Length;
      var pts = new System.Collections.Generic.List<PointF>();
      float step = count > 1 ? pw / (float)(count - 1) : 0;
      for (int i = 0; i < count; i++)
      {
        if (double.IsNaN(s[i])) continue;
        float x = count > 1 ? left + step * i : left + pw / 2f;
        float y = top + ph - (float)((s[i] - mn) / (mx - mn)) * ph;
        pts.Add(new PointF(x, y));
      }
      if (pts.Count == 0) return;
      using (var pen = new Pen(color, 2f))
      using (var dot = new SolidBrush(color))
      {
        if (pts.Count > 1) g.DrawLines(pen, pts.ToArray());
        foreach (PointF p in pts) g.FillEllipse(dot, p.X - 2.5f, p.Y - 2.5f, 5f, 5f);
      }
    }

    /// <summary>Einfaches Anbieter-Icon ("Open-Meteo") fuer die *ProviderImage-Properties.</summary>
    public static string ProviderBadge()
    {
      try
      {
        Directory.CreateDirectory(Dir);
        string path = Path.Combine(Dir, "provider_openmeteo.png");
        using (var bmp = new Bitmap(128, 36, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
          g.SmoothingMode = SmoothingMode.AntiAlias;
          g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
          g.Clear(Color.Transparent);
          using (var path2 = RoundedRect(new Rectangle(0, 0, 127, 35), 8))
          using (var fill = new LinearGradientBrush(new Rectangle(0, 0, 128, 36), Color.FromArgb(255, 40, 130, 200), Color.FromArgb(255, 20, 70, 140), 90f))
            g.FillPath(fill, path2);
          using (var font = new Font("Segoe UI", 11f, FontStyle.Bold))
          using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            g.DrawString("Open-Meteo", font, Brushes.White, new RectangleF(0, 0, 128, 36), sf);
          bmp.Save(path, ImageFormat.Png);
        }
        return path;
      }
      catch (Exception ex)
      {
        MediaPortal.GUI.Library.Log.Error("WorldWeather: provider badge failed: {0}", ex.Message);
        return "";
      }
    }

    private static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
      var gp = new GraphicsPath();
      int d = radius * 2;
      gp.AddArc(r.X, r.Y, d, d, 180, 90);
      gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
      gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
      gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
      gp.CloseFigure();
      return gp;
    }
  }
}
