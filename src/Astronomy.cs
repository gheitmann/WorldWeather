using System;
using System.Globalization;

namespace WorldWeather
{
  public struct HorizontalPos
  {
    public double Altitude; // degrees
    public double Azimuth;  // degrees, 0 = north, clockwise
  }

  public struct MoonInfo
  {
    public HorizontalPos Pos;
    public double DistanceKm;
    public double IlluminatedFraction; // 0..1
    public bool Waxing;
    public double PhaseAgeDays;
    public int PhaseIndex; // 0..15
  }

  public static class Astronomy
  {
    private const double Deg = Math.PI / 180.0;

    private static double Norm(double a)
    {
      a = a % 360.0;
      return a < 0 ? a + 360.0 : a;
    }

    private static double SinDeg(double a) { return Math.Sin(a * Deg); }
    private static double CosDeg(double a) { return Math.Cos(a * Deg); }

    private static double JulianDate(DateTime utc)
    {
      return utc.ToUniversalTime().ToOADate() + 2415018.5;
    }

    /// <summary>Sonnenposition (NOAA-Naeherung).</summary>
    public static HorizontalPos SunPosition(DateTime utc, double lat, double lon)
    {
      double jd = JulianDate(utc);
      double n = jd - 2451545.0;
      double L = Norm(280.460 + 0.9856474 * n);
      double g = Norm(357.528 + 0.9856003 * n);
      double lambda = Norm(L + 1.915 * SinDeg(g) + 0.020 * SinDeg(2 * g));
      double eps = 23.439 - 0.0000004 * n;
      double ra = Math.Atan2(CosDeg(eps) * SinDeg(lambda), CosDeg(lambda)) / Deg;
      double dec = Math.Asin(SinDeg(eps) * SinDeg(lambda)) / Deg;
      double gmst = Norm(280.46061837 + 360.98564736629 * n);
      double ha = Norm(gmst + lon - ra);
      double sinAlt = SinDeg(lat) * SinDeg(dec) + CosDeg(lat) * CosDeg(dec) * CosDeg(ha);
      double alt = Math.Asin(Math.Max(-1.0, Math.Min(1.0, sinAlt))) / Deg;
      double az = Math.Atan2(SinDeg(ha), CosDeg(ha) * SinDeg(lat) - Math.Tan(dec * Deg) * CosDeg(lat)) / Deg;
      az = Norm(az + 180.0);
      var p = new HorizontalPos();
      p.Altitude = alt;
      p.Azimuth = az;
      return p;
    }

    public static double SunDistanceAu(DateTime utc)
    {
      double n = JulianDate(utc) - 2451545.0;
      double g = Norm(357.528 + 0.9856003 * n);
      return 1.00014 - 0.01671 * CosDeg(g) - 0.00014 * CosDeg(2 * g);
    }

    /// <summary>Mondposition, Entfernung, Phasen (vereinfachte Meeus-Terme).</summary>
    public static MoonInfo Moon(DateTime utc, double lat, double lon)
    {
      double jd = JulianDate(utc);
      double T = (jd - 2451545.0) / 36525.0;
      double Lp = Norm(218.3164477 + 481267.88123421 * T);
      double D = Norm(297.8501921 + 445267.1114034 * T);
      double M = Norm(357.5291092 + 35999.0502909 * T);
      double Mp = Norm(134.9633964 + 477198.8675055 * T);
      double F = Norm(93.2720950 + 483202.0175233 * T);
      double lambda = Norm(Lp + 6.289 * SinDeg(Mp) + 1.274 * SinDeg(2 * D - Mp) + 0.658 * SinDeg(2 * D) + 0.214 * SinDeg(2 * Mp) - 0.186 * SinDeg(M) - 0.114 * SinDeg(2 * F));
      double beta = 5.128 * SinDeg(F) + 0.280 * SinDeg(Mp + F) + 0.277 * SinDeg(Mp - F) + 0.173 * SinDeg(2 * D - F) + 0.055 * SinDeg(2 * D + F - Mp) + 0.046 * SinDeg(2 * D - F - Mp);
      double dist = 385000.56 - 20905.355 * CosDeg(Mp) - 3699.111 * CosDeg(2 * D - Mp) - 2956.616 * CosDeg(2 * D) - 569.925 * CosDeg(2 * Mp);
      double eps = 23.439 - 0.0000004 * (jd - 2451545.0);
      double sinLam = SinDeg(lambda);
      double ra = Math.Atan2(SinDeg(lambda) * CosDeg(eps) - Math.Tan(beta * Deg) * SinDeg(eps), CosDeg(lambda)) / Deg;
      double dec = Math.Asin(SinDeg(beta) * CosDeg(eps) + CosDeg(beta) * SinDeg(eps) * sinLam) / Deg;
      double gmst = Norm(280.46061837 + 360.98564736629 * (jd - 2451545.0));
      double ha = Norm(gmst + lon - ra);
      double sinAlt = SinDeg(lat) * SinDeg(dec) + CosDeg(lat) * CosDeg(dec) * CosDeg(ha);
      double alt = Math.Asin(Math.Max(-1.0, Math.Min(1.0, sinAlt))) / Deg;
      double az = Norm(Math.Atan2(SinDeg(ha), CosDeg(ha) * SinDeg(lat) - Math.Tan(dec * Deg) * CosDeg(lat)) / Deg + 180.0);

      var mi = new MoonInfo();
      mi.Pos.Altitude = alt;
      mi.Pos.Azimuth = az;
      mi.DistanceKm = dist;

      // Elongation zur Sonne -> Phasenwinkel
      HorizontalPos sp = SunPosition(utc, lat, lon);
      double sunL = SunEclipticLongitude(utc);
      double elong = Norm(lambda - sunL);
      double phaseAngle = 180.0 - (Math.Abs(elong) <= 180.0 ? Math.Abs(elong) : 360.0 - Math.Abs(elong)); // 0 = full, 180 = new
      mi.IlluminatedFraction = (1.0 + CosDeg(phaseAngle)) / 2.0;
      mi.Waxing = elong < 180.0;
      mi.PhaseAgeDays = mi.Waxing ? mi.IlluminatedFraction * 14.765 : 29.53 - mi.IlluminatedFraction * 14.765;
      mi.PhaseIndex = ((int)Math.Round(mi.PhaseAgeDays / 29.53 * 16.0)) % 16;
      return mi;
    }

    private static double SunEclipticLongitude(DateTime utc)
    {
      double n = JulianDate(utc) - 2451545.0;
      double L = Norm(280.460 + 0.9856474 * n);
      double g = Norm(357.528 + 0.9856003 * n);
      return Norm(L + 1.915 * SinDeg(g) + 0.020 * SinDeg(2 * g));
    }

    public static string MoonPhaseName(double fraction, bool waxing)
    {
      if (fraction < 0.03) return "New moon";
      if (fraction > 0.97) return "Full moon";
      if (fraction < 0.47) return waxing ? "Waxing crescent" : "Waning crescent";
      if (Math.Abs(fraction - 0.5) <= 0.03) return waxing ? "First quarter" : "Last quarter";
      return waxing ? "Waxing gibbous" : "Waning gibbous";
    }

    /// <summary>Sucht Auf-/Untergang (Alt=0) und Kulmination (max. Alt) ueber 24h ab 12h vor utcNoon (UTC).</summary>
    public static void MoonTimes(DateTime utcNoon, double lat, double lon, out DateTime? rise, out DateTime? set, out DateTime culminationUtc)
    {
      rise = null; set = null; culminationUtc = utcNoon;
      DateTime start = utcNoon.AddHours(-12);
      double maxAlt = double.MinValue;
      DateTime maxTime = start;
      double prevAlt = Moon(start, lat, lon).Pos.Altitude;
      DateTime prevTime = start;
      for (int i = 5; i <= 24 * 60 + 5; i += 5)
      {
        DateTime t = start.AddMinutes(i);
        double alt = Moon(t, lat, lon).Pos.Altitude;
        if (alt > maxAlt) { maxAlt = alt; maxTime = t; }
        if (prevAlt <= 0 && alt > 0 && rise == null) rise = InterpTime(prevTime, prevAlt, t, alt);
        if (prevAlt >= 0 && alt < 0 && set == null) set = InterpTime(prevTime, prevAlt, t, alt);
        prevAlt = alt; prevTime = t;
      }
      culminationUtc = maxTime;
    }

    private static DateTime InterpTime(DateTime t0, double a0, DateTime t1, double a1)
    {
      double f = a0 / (a0 - a1);
      return t0.AddSeconds((t1 - t0).TotalSeconds * f);
    }

    public static DateTime SunCulminationTime(DateTime utcNoon, double lat, double lon)
    {
      DateTime start = utcNoon.AddHours(-12);
      double maxAlt = double.MinValue;
      DateTime maxTime = start;
      for (int i = 0; i <= 24 * 60; i += 5)
      {
        DateTime t = start.AddMinutes(i);
        double alt = SunPosition(t, lat, lon).Altitude;
        if (alt > maxAlt) { maxAlt = alt; maxTime = t; }
      }
      return maxTime;
    }

    #region Zodiac

    private static readonly string[] ZodiacNames = { "Capricorn", "Aquarius", "Pisces", "Aries", "Taurus", "Gemini", "Cancer", "Leo", "Virgo", "Libra", "Scorpius", "Sagittarius" };
    private static readonly string[] ZodiacFiles = { "capricornus", "aquarius", "pisces", "aries", "taurus", "gemini", "cancer", "leo", "virgo", "libra", "scorpius", "sagittarius" };
    private static readonly string[] ZodiacRanges =
    {
      "Dec 22 - Jan 19", "Jan 20 - Feb 18", "Feb 19 - Mar 20", "Mar 21 - Apr 19", "Apr 20 - May 20", "May 21 - Jun 20",
      "Jun 21 - Jul 22", "Jul 23 - Aug 22", "Aug 23 - Sep 22", "Sep 23 - Oct 22", "Oct 23 - Nov 21", "Nov 22 - Dec 21"
    };

    private static int ZodiacIndex(DateTime date)
    {
      int m = date.Month, d = date.Day;
      if ((m == 12 && d >= 22) || (m == 1 && d <= 19)) return 0;
      if ((m == 1 && d >= 20) || (m == 2 && d <= 18)) return 1;
      if ((m == 2 && d >= 19) || (m == 3 && d <= 20)) return 2;
      if ((m == 3 && d >= 21) || (m == 4 && d <= 19)) return 3;
      if ((m == 4 && d >= 20) || (m == 5 && d <= 20)) return 4;
      if ((m == 5 && d >= 21) || (m == 6 && d <= 20)) return 5;
      if ((m == 6 && d >= 21) || (m == 7 && d <= 22)) return 6;
      if ((m == 7 && d >= 23) || (m == 8 && d <= 22)) return 7;
      if ((m == 8 && d >= 23) || (m == 9 && d <= 22)) return 8;
      if ((m == 9 && d >= 23) || (m == 10 && d <= 22)) return 9;
      if ((m == 10 && d >= 23) || (m == 11 && d <= 21)) return 10;
      return 11;
    }

    public static string ZodiacName(DateTime date) { return ZodiacNames[ZodiacIndex(date)]; }
    public static string ZodiacRange(DateTime date) { return ZodiacRanges[ZodiacIndex(date)]; }
    public static string ZodiacFile(DateTime date) { return ZodiacFiles[ZodiacIndex(date)]; }

    #endregion

    #region Holidays / Seasons

    /// <summary>Ostern (anonymer gregorianischer Algorithmus).</summary>
    public static DateTime Easter(int year)
    {
      int a = year % 19, b = year / 100, c = year % 100, d = b / 4, e = b % 4, f = (b + 8) / 25,
          g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4,
          l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451,
          month = (h + l - 7 * m + 114) / 31, day = ((h + l - 7 * m + 114) % 31) + 1;
      return new DateTime(year, month, day);
    }

    public static DateTime NextOccurrence(Func<int, DateTime> dateInYear, DateTime today)
    {
      DateTime d = dateInYear(today.Year);
      if (d.Date < today.Date) d = dateInYear(today.Year + 1);
      return d;
    }

    public static DateTime Fixed(int month, int day, int year)
    {
      int dmax = DateTime.DaysInMonth(year, month);
      return new DateTime(year, month, Math.Min(day, dmax));
    }

    #endregion
  }
}
