using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using MediaPortal.Configuration;
using MediaPortal.GUI.Library;
using Newtonsoft.Json.Linq;

namespace WorldWeather
{
  /// <summary>Phase 2/3: Uebersetzungen, Ortsdaten, Astronomie, Kalender, Bilder, Feeds, Historie, Charts.</summary>
  public static class WeatherExtras
  {
    private const double Deg = Math.PI / 180.0;

    private static readonly HttpClient Http = CreateHttp();
    private static HttpClient CreateHttp()
    {
      var c = new HttpClient();
      c.Timeout = TimeSpan.FromSeconds(30);
      c.DefaultRequestHeaders.UserAgent.ParseAdd("MediaPortal-WorldWeather/1.1");
      return c;
    }

    private static string ResolveRedirect(string url, System.Net.Http.HttpResponseMessage resp)
    {
      Uri loc = resp.Headers.Location;
      if (loc == null) throw new Exception("redirect without Location: " + (int)resp.StatusCode);
      return loc.IsAbsoluteUri ? loc.ToString() : new Uri(new Uri(url), loc).ToString();
    }

    /// <summary>GET als String, folgt auch 308/307/303 (HttpClient net472 nicht immer).</summary>
    private static string GetStringWithRedirects(string url)
    {
      for (int i = 0; i < 4; i++)
      {
        var resp = Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        int code = (int)resp.StatusCode;
        if (code >= 300 && code < 400)
        {
          string next = ResolveRedirect(url, resp);
          resp.Dispose();
          url = next;
          continue;
        }
        resp.EnsureSuccessStatusCode();
        return resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
      }
      throw new Exception("too many redirects");
    }

    /// <summary>GET als Bytes, folgt Redirects inkl. 308.</summary>
    private static byte[] GetBytesWithRedirects(string url)
    {
      for (int i = 0; i < 4; i++)
      {
        var resp = Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        int code = (int)resp.StatusCode;
        if (code >= 300 && code < 400)
        {
          string next = ResolveRedirect(url, resp);
          resp.Dispose();
          url = next;
          continue;
        }
        resp.EnsureSuccessStatusCode();
        return resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
      }
      throw new Exception("too many redirects");
    }

    private static void Set(string tag, string value)
    {
      GUIPropertyManager.SetProperty("#WorldWeather." + tag, value ?? "");
    }

    private static string F(double v, string fmt)
    {
      return double.IsNaN(v) ? "" : v.ToString(fmt, CultureInfo.InvariantCulture);
    }

    public static string ThumbsDir
    {
      get
      {
        string root;
        try { root = Config.GetFolder(Config.Dir.Thumbs); }
        catch (Exception) { root = Path.GetTempPath(); }
        return Path.Combine(root, "WorldWeather");
      }
    }

    private static string SkinDir
    {
      get
      {
        try { return Config.GetSubFolder(Config.Dir.Skin, Config.SkinName); }
        catch (Exception) { return ""; }
      }
    }

    private static string FindSkinFile(params string[] relativeParts)
    {
      string skin = SkinDir;
      if (string.IsNullOrEmpty(skin)) return "";
      foreach (string rel in relativeParts)
      {
        string p = Path.Combine(skin, rel.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(p)) return p;
      }
      return "";
    }

    #region Translations

    private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>
    {
      {"AllSaintsDay","All Saints' Day"},{"AscensionDay","Ascension Day"},{"AssumptionDay","Assumption Day"},
      {"AutumnSeason","Autumn season"},{"BarometricPressure","Barometric pressure"},{"Chart","Chart"},
      {"ChristmasDay","Christmas Day"},{"CivilTwilightEvening","Civil twilight (evening)"},
      {"CivilTwilightMorning","Civil twilight (morning)"},{"CloudCoverage","Cloud coverage"},{"Condition","Condition"},
      {"CorpusChristi","Corpus Christi"},{"CurrentCondition","Current condition"},{"Day","Day"},{"Daylight","Daylight"},
      {"DewPoint","Dew point"},{"EasterSunday","Easter Sunday"},{"Epiphany","Epiphany"},{"Feed","Weather feed"},
      {"ForecastCondition","Forecast condition"},{"GeoClock","Geo clock"},{"GoodFriday","Good Friday"},{"Holiday","Holiday"},
      {"HolyThursday","Maundy Thursday"},{"Humidity","Humidity"},{"Location","Location"},{"MoonAltitude","Moon altitude"},
      {"MoonAzimuth","Moon azimuth"},{"MoonCulmination","Moon culmination"},{"MoonDiameter","Moon diameter"},
      {"MoonDistance","Moon distance"},{"MoonPhase","Moon phase"},{"Moonrise","Moonrise"},{"Moonset","Moonset"},
      {"NewYear","New Year"},{"PictureOfDay","Picture of the day"},{"Precipitation","Precipitation"},{"Pressure","Pressure"},
      {"Provider","Provider"},{"ReformationDay","Reformation Day"},{"RefreshDateTime","Last update"},
      {"SatelliteImage","Satellite image"},{"Season","Season"},{"SpringSeason","Spring season"},{"StarrySky","Starry sky"},
      {"SummerSeason","Summer season"},{"SunAltitude","Sun altitude"},{"SunAzimuth","Sun azimuth"},
      {"SunCulmination","Sun culmination"},{"SunDiameter","Sun diameter"},{"SunDistance","Sun distance"},
      {"Sunrise","Sunrise"},{"Sunset","Sunset"},{"SunshineDuration","Sunshine duration"},{"Temperature","Temperature"},
      {"TemperatureFeelsLike","Feels like"},{"UVIndex","UV index"},{"Visibility","Visibility"},{"Week","Week"},
      {"WhitSunday","Whit Sunday"},{"Wind","Wind"},{"WindSpeed","Wind speed"},{"WinterSeason","Winter season"},{"Zodiac","Zodiac"}
    };

    public static void PublishTranslations()
    {
      foreach (KeyValuePair<string, string> kv in Tr) Set("Translation" + kv.Key, Lang.T(kv.Key, kv.Value));
    }

    #endregion

    #region Location

    private static void PublishLocation(WeatherSnapshot snap, WeatherLocation loc)
    {
      DateTime locTime = snap.Now != null && snap.Now.Time != DateTime.MinValue ? snap.Now.Time : DateTime.Now;
      Set("LocationTime", locTime.ToString("HH:mm", CultureInfo.InvariantCulture));
      Set("LocationDate", locTime.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
      Set("LocationTimezoneDescription", snap.TimeZone);
      Set("LocationCoordinates", string.Format(CultureInfo.InvariantCulture, "{0:0.####}, {1:0.####}", loc.Latitude, loc.Longitude));
      Set("LocationCoordinatesDegree", string.Format(CultureInfo.InvariantCulture, "{0:0.###}° {1}, {2:0.###}° {3}",
        Math.Abs(loc.Latitude), loc.Latitude >= 0 ? "N" : "S", Math.Abs(loc.Longitude), loc.Longitude >= 0 ? "E" : "W"));
      Set("LocationCountry", loc.Country ?? "");
      Set("LocationDescription", string.IsNullOrEmpty(loc.Country) ? loc.Name : loc.Name + ", " + loc.Country);
      Set("LocationPostalCode", "");
      Set("LocationCityCode", "");
      Set("RefreshDate", DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
    }

    #endregion

    #region Today extras

    private static void PublishTodayExtras(WeatherSnapshot snap, WeatherLocation loc)
    {
      WeatherNow now = snap.Now;
      if (now == null) return;
      Set("TodayIconDescription", Wmo.Condition(now.WeatherCode));
      Set("TodayUVIndex", snap.Days.Count > 0 && !double.IsNaN(snap.Days[0].UvIndexMax)
        ? Math.Round(snap.Days[0].UvIndexMax, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture) : "");
      Set("TodayVisibility", double.IsNaN(snap.VisibilityNow) ? "" :
        snap.VisibilityNow >= 1000 ? (snap.VisibilityNow / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " km"
                                   : snap.VisibilityNow.ToString("0", CultureInfo.InvariantCulture) + " m");
      Set("TodayWind", WeatherTags.Wind(loc, now.WindSpeed));
      Set("TodayUVIndexImage", "");
      // Luftdruck-Tendenz aus der naechsten Stunde
      string trend = "";
      if (snap.Hours.Count > 1 && !double.IsNaN(now.Pressure) && !double.IsNaN(snap.Hours[1].Pressure))
      {
        double d = snap.Hours[1].Pressure - now.Pressure;
        trend = d > 0.5 ? "rising" : d < -0.5 ? "falling" : "steady";
      }
      if (trend == "") trend = "steady";
      Set("TodayBarometricPressureImage", FindSkinFile("Media/WorldWeather/Condition/" + trend + ".png"));
      Set("ForecastDayCount", snap.Days.Count.ToString(CultureInfo.InvariantCulture));
      Set("ForecastHourProvider", "Open-Meteo");
      Set("HourForecastProvider", "Open-Meteo");
      string badge = Charts.ProviderBadge();
      foreach (string t in new[] { "ProviderImage", "ForecastProviderImage", "HourForecastProviderImage", "ForecastHourProviderImage",
                                   "HistoryProviderImage", "HistoryDayProviderImage", "HistoryYearProviderImage" })
        Set(t, badge);
    }

    #endregion

    #region Astronomy

    private static string LocalHHmm(DateTime utc, int offsetSeconds)
    {
      return utc.AddSeconds(offsetSeconds).ToString("HH:mm", CultureInfo.InvariantCulture);
    }

    private static string Duration(double seconds)
    {
      if (double.IsNaN(seconds) || seconds < 0) return "";
      int mins = (int)Math.Round(seconds / 60.0);
      return string.Format(CultureInfo.InvariantCulture, "{0} h {1:00} min", mins / 60, mins % 60);
    }

    private static void PublishAstronomy(WeatherSnapshot snap, WeatherLocation loc)
    {
      DateTime nowUtc = DateTime.UtcNow;
      int off = snap.UtcOffsetSeconds;
      double lat = loc.Latitude, lon = loc.Longitude;

      // Sonne
      HorizontalPos sp = Astronomy.SunPosition(nowUtc, lat, lon);
      Set("LocationSunAltitude", F(sp.Altitude, "0.0") + "°");
      Set("LocationSunAzimuth", F(sp.Azimuth, "0.0") + "°");
      string rise = "", set = "";
      double daylightSec = double.NaN, sunshineSec = double.NaN;
      if (snap.Days.Count > 0)
      {
        rise = TimeOfIso(snap.Days[0].Sunrise);
        set = TimeOfIso(snap.Days[0].Sunset);
        daylightSec = snap.Days[0].DaylightSeconds;
        sunshineSec = snap.Days[0].SunshineSeconds;
      }
      Set("LocationSunriseTime", rise);
      Set("LocationSunsetTime", set);
      Set("LocationDaylightStart", rise);
      Set("LocationDaylightEnd", set);
      Set("LocationDaylightDescription", rise != "" && set != "" ? rise + " - " + set : "");
      Set("LocationCivilTwilightMorningTime", ShiftHHmm(rise, -30));
      Set("LocationCivilTwilightEveningTime", ShiftHHmm(set, 30));
      Set("LocationSunshineDuration", Duration(sunshineSec));
      if (double.IsNaN(daylightSec) && snap.Days.Count > 0) daylightSec = snap.Days[0].DaylightSeconds;
      // Kulmination ueber den lokalen Tag (UTC-Fenster)
      DateTime localMidnightUtc = (snap.Now != null && snap.Now.Time != DateTime.MinValue ? snap.Now.Time.Date : DateTime.Today).AddSeconds(-off);
      DateTime culmUtc = Astronomy.SunCulminationTime(localMidnightUtc.AddHours(12), lat, lon);
      Set("LocationSunCulminationTime", LocalHHmm(culmUtc, off));
      double au = Astronomy.SunDistanceAu(nowUtc);
      Set("LocationSunDistance", (au * 149.598).ToString("0.0", CultureInfo.InvariantCulture) + " M km");
      Set("LocationSunDiameter", (0.5333 / au).ToString("0.00", CultureInfo.InvariantCulture) + "°");

      // Mond
      MoonInfo mi = Astronomy.Moon(nowUtc, lat, lon);
      Set("LocationMoonAltitude", F(mi.Pos.Altitude, "0.0") + "°");
      Set("LocationMoonAzimuth", F(mi.Pos.Azimuth, "0.0") + "°");
      Set("LocationMoonDistance", mi.DistanceKm.ToString("0", CultureInfo.InvariantCulture) + " km");
      double moonDiam = 2.0 * Math.Atan(1737.4 / mi.DistanceKm) / Deg;
      Set("LocationMoonDiameter", moonDiam.ToString("0.00", CultureInfo.InvariantCulture) + "°");
      Set("LocationMoonPhase", Astronomy.MoonPhaseName(mi.IlluminatedFraction, mi.Waxing));
      Set("LocationMoonPhaseImage", FindSkinFile(
        "Media/WorldWeather/Moon/high/" + mi.PhaseIndex + ".png", "Media/WorldWeather/Moon/High/" + mi.PhaseIndex + ".png",
        "Media/WorldWeather/Moon/low/" + mi.PhaseIndex + ".png"));
      DateTime? mr, ms; DateTime mc;
      Astronomy.MoonTimes(localMidnightUtc.AddHours(12), lat, lon, out mr, out ms, out mc);
      Set("LocationMoonriseTime", mr.HasValue ? LocalHHmm(mr.Value, off) : "");
      Set("LocationMoonsetTime", ms.HasValue ? LocalHHmm(ms.Value, off) : "");
      Set("LocationMoonCulminationTime", LocalHHmm(mc, off));

      // Sternzeichen
      DateTime localDate = (snap.Now != null && snap.Now.Time != DateTime.MinValue ? snap.Now.Time : DateTime.Now).Date;
      Set("TodayZodiac", Astronomy.ZodiacName(localDate));
      Set("TodayZodiacDateRange", Astronomy.ZodiacRange(localDate));
      string zFile = Astronomy.ZodiacFile(localDate);
      string zImg = FindSkinFile("Media/WorldWeather/Astronomy/High/" + zFile + ".png", "Media/WorldWeather/Astronomy/high/" + zFile + ".png",
                                 "Media/WorldWeather/Astronomy/Low/" + zFile + ".png");
      Set("TodayZodiacImage", zImg);
      Set("ImageZodiac", zImg);
      Set("ImageZodiacEnabled", zImg != "" ? "true" : "false");
    }

    private static string TimeOfIso(string iso)
    {
      if (string.IsNullOrEmpty(iso)) return "";
      int i = iso.IndexOf('T');
      if (i >= 0 && iso.Length >= i + 6) return iso.Substring(i + 1, 5);
      return iso;
    }

    private static string ShiftHHmm(string hhmm, int minutes)
    {
      if (string.IsNullOrEmpty(hhmm)) return "";
      int h, m;
      string[] p = hhmm.Split(':');
      if (p.Length < 2 || !int.TryParse(p[0], out h) || !int.TryParse(p[1], out m)) return "";
      int total = ((h * 60 + m + minutes) % 1440 + 1440) % 1440;
      return (total / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (total % 60).ToString("00", CultureInfo.InvariantCulture);
    }

    #endregion

    #region Calendar

    private static void SetHoliday(string name, DateTime d)
    {
      Set("Calendar" + name, d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
      Set("Calendar" + name + "WeekDay", Lang.DayName(d));
    }

    private static int IsoWeek(DateTime d)
    {
      var cal = CultureInfo.InvariantCulture.Calendar;
      return cal.GetWeekOfYear(d, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
    }

    private static void PublishCalendar(WeatherConfig cfg)
    {
      DateTime today = DateTime.Now.Date;
      Set("CalendarDay", today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
      Set("CalendarWeek", IsoWeek(today).ToString(CultureInfo.InvariantCulture));
      SetHoliday("NewYear", Astronomy.NextOccurrence(y => Astronomy.Fixed(1, 1, y), today));
      SetHoliday("Epiphany", Astronomy.NextOccurrence(y => Astronomy.Fixed(1, 6, y), today));
      SetHoliday("HolyThursday", Astronomy.NextOccurrence(y => Astronomy.Easter(y).AddDays(-3), today));
      SetHoliday("GoodFriday", Astronomy.NextOccurrence(y => Astronomy.Easter(y).AddDays(-2), today));
      SetHoliday("EasterSunday", Astronomy.NextOccurrence(y => Astronomy.Easter(y), today));
      SetHoliday("WhitSunday", Astronomy.NextOccurrence(y => Astronomy.Easter(y).AddDays(49), today));
      SetHoliday("AscensionDay", Astronomy.NextOccurrence(y => Astronomy.Easter(y).AddDays(39), today));
      SetHoliday("CorpusChristi", Astronomy.NextOccurrence(y => Astronomy.Easter(y).AddDays(60), today));
      SetHoliday("AssumptionDay", Astronomy.NextOccurrence(y => Astronomy.Fixed(8, 15, y), today));
      SetHoliday("AllSaintsDay", Astronomy.NextOccurrence(y => Astronomy.Fixed(11, 1, y), today));
      SetHoliday("ReformationDay", Astronomy.NextOccurrence(y => Astronomy.Fixed(10, 31, y), today));
      SetHoliday("ChristmasDay", Astronomy.NextOccurrence(y => Astronomy.Fixed(12, 25, y), today));
      SetHoliday("SpringSeason", Astronomy.NextOccurrence(y => Astronomy.Fixed(3, 20, y), today));
      SetHoliday("SummerSeason", Astronomy.NextOccurrence(y => Astronomy.Fixed(6, 21, y), today));
      SetHoliday("AutumnSeason", Astronomy.NextOccurrence(y => Astronomy.Fixed(9, 22, y), today));
      SetHoliday("WinterSeason", Astronomy.NextOccurrence(y => Astronomy.Fixed(12, 21, y), today));

      for (int i = 0; i < 5; i++)
      {
        string p = "CalendarSelfDefined" + i.ToString(CultureInfo.InvariantCulture);
        string day = "", wd = "", desc = "";
        if (i < cfg.Events.Count)
        {
          WeatherEvent ev = cfg.Events[i];
          int dd, mm;
          string date = (ev.Date ?? "").Replace("/", ".").Replace("-", ".").TrimEnd('.');
          string[] parts = date.Split('.');
          if (parts.Length >= 2 && int.TryParse(parts[0], out dd) && int.TryParse(parts[1], out mm) && mm >= 1 && mm <= 12)
          {
            DateTime cand;
            try
            {
              int dmax = DateTime.DaysInMonth(today.Year, mm);
              cand = new DateTime(today.Year, mm, Math.Min(dd, dmax));
              if (cand.Date < today) cand = new DateTime(today.Year + 1, mm, Math.Min(dd, DateTime.DaysInMonth(today.Year + 1, mm)));
              day = cand.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
              wd = Lang.DayName(cand);
            }
            catch (Exception) { }
          }
          desc = ev.Description ?? "";
        }
        Set(p + "Day", day);
        Set(p + "WeekDay", wd);
        Set(p + "DayDescription", desc);
      }
    }

    #endregion

    #region Images

    private static string DownloadImage(string url, string key)
    {
      try
      {
        if (string.IsNullOrEmpty(url)) return "";
        Directory.CreateDirectory(ThumbsDir);
        string[] exts = { ".jpg", ".png", ".gif", ".bmp" };
        foreach (string ext in exts)
        {
          string existing = Path.Combine(ThumbsDir, key + ext);
          if (File.Exists(existing))
          {
            if ((DateTime.Now - File.GetLastWriteTime(existing)).TotalHours < 12.0) return existing;
            break;
          }
        }
        byte[] bytes = GetBytesWithRedirects(url);
        if (bytes == null || bytes.Length < 100) return "";
        string low = url.ToLowerInvariant();
        string chosen = low.Contains(".png") || (bytes.Length > 8 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47) ? ".png" : ".jpg";
        string path = Path.Combine(ThumbsDir, key + chosen);
        // alte Variante mit anderer Endung entfernen
        foreach (string ext in exts)
        {
          string old = Path.Combine(ThumbsDir, key + ext);
          if (old != path && File.Exists(old)) { try { File.Delete(old); } catch (Exception) { } }
        }
        File.WriteAllBytes(path, bytes);
        return path;
      }
      catch (Exception ex)
      {
        Log.Error("WorldWeather: image {0} ({1}) failed: {2}", key, url, ex.Message);
        foreach (string ext in new[] { ".jpg", ".png", ".gif", ".bmp" })
        {
          string existing = Path.Combine(ThumbsDir, key + ext);
          if (File.Exists(existing)) return existing;
        }
        return "";
      }
    }

    private static void PublishImages(WeatherSnapshot snap, WeatherLocation loc, WeatherConfig cfg)
    {
      Set("ImageView", "Flat");

      // GeoClock
      bool day = snap.Now == null || snap.Now.IsDay;
      string geo = FindSkinFile(
        "Media/WorldWeather/GeoClock/high/" + (day ? "day.png" : "night.png"),
        "Media/WorldWeather/GeoClock/High/" + (day ? "day.png" : "night.png"),
        "Media/WorldWeather/GeoClock/low/" + (day ? "day.png" : "night.png"));
      Set("ImageGeoClock", geo);

      string firstLabel = "", firstThumb = "";
      for (int i = 0; i < 11; i++)
      {
        string p = "ImageWeather" + i.ToString(CultureInfo.InvariantCulture);
        string path = "";
        if (i < cfg.Images.Count && !string.IsNullOrEmpty(cfg.Images[i].Url) && cfg.Images[i].Url.ToLowerInvariant().StartsWith("http"))
          path = DownloadImage(cfg.Images[i].Url, "ImageWeather" + i.ToString(CultureInfo.InvariantCulture));
        Set(p, path);
        Set(p + "Enabled", path != "" ? "true" : "false");
        Set(p + "Description", i < cfg.Images.Count ? (cfg.Images[i].Description ?? "") : "");
        if (firstThumb == "" && path != "")
        {
          firstThumb = path;
          firstLabel = i < cfg.Images.Count ? (cfg.Images[i].Description ?? "") : "";
        }
      }
      Set("ImageSelectedLabel", firstLabel);
      Set("ImageSelectedThumb", firstThumb);

      string pod = DownloadImage(cfg.PictureOfDayUrl, "PictureOfDay");
      Set("ImagePictureOfDay", pod);
      Set("ImagePictureOfDayEnabled", pod != "" ? "true" : "false");
      Set("ImagePictureOfDayTitle", pod != "" ? "Picture of the day" : "");
      Set("ImagePictureOfDayDescription", "");
      Set("ImagePictureOfDayDate", pod != "" ? DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : "");

      Set("ImageSatellite", DownloadImage(cfg.SatelliteUrl, "Satellite"));
      string sky = DownloadImage(cfg.StarrySkyUrl, "StarrySky");
      Set("ImageStarrySky", sky);
      Set("ImageStarrySkyEnabled", sky != "" ? "true" : "false");
      Set("ImageStarrySkyDescription", sky != "" ? (cfg.StarrySkyDescription ?? "") : "");
    }

    #endregion

    #region Feeds

    private static string StripHtml(string s)
    {
      if (string.IsNullOrEmpty(s)) return "";
      s = Regex.Replace(s, "<[^>]+>", " ");
      s = System.Net.WebUtility.HtmlDecode(s);
      s = Regex.Replace(s, "\\s+", " ").Trim();
      return s.Length > 300 ? s.Substring(0, 300) + "..." : s;
    }

    private static bool ReadFeed(string url, out string title, out string text)
    {
      title = ""; text = "";
      try
      {
        string body = GetStringWithRedirects(url);
        var doc = new XmlDocument();
        doc.LoadXml(body);
        XmlElement feedTitle = (XmlElement)doc.SelectSingleNode("//*[local-name()='channel']/*[local-name()='title']") ??
                               (XmlElement)doc.SelectSingleNode("//*[local-name()='feed']/*[local-name()='title']");
        title = feedTitle != null ? StripHtml(feedTitle.InnerText) : "";
        XmlElement item = (XmlElement)doc.SelectSingleNode("//*[local-name()='item']") ??
                          (XmlElement)doc.SelectSingleNode("//*[local-name()='entry']");
        if (item != null)
        {
          XmlNode itTitle = item.SelectSingleNode("*[local-name()='title']");
          XmlNode itDesc = item.SelectSingleNode("*[local-name()='description']") ?? item.SelectSingleNode("*[local-name()='summary']");
          string t = itTitle != null ? StripHtml(itTitle.InnerText) : "";
          string d = itDesc != null ? StripHtml(itDesc.InnerText) : "";
          text = d == "" ? t : t + " - " + d;
        }
        if (title == "" && text == "") return false;
        if (title == "") title = url;
        return true;
      }
      catch (Exception ex)
      {
        Log.Error("WorldWeather: feed {0} failed: {1}", url, ex.Message);
        return false;
      }
    }

    private static void PublishFeeds(WeatherConfig cfg)
    {
      bool any = false;
      for (int i = 0; i < 3; i++)
      {
        string p = "Feed" + i.ToString(CultureInfo.InvariantCulture);
        string title = "", text = "";
        if (i < cfg.Feeds.Count && ReadFeed(cfg.Feeds[i], out title, out text))
        {
          any = true;
          Set(p + "Description", title);
          Set(p + "Text", text);
        }
        else
        {
          Set(p + "Description", "");
          Set(p + "Text", "");
        }
      }
      Set("Feed", any ? "true" : "false");
      Set("FeedEnabled", any ? "true" : "false");
    }

    #endregion

    #region History

    private static string HistoryCacheFile { get { return Path.Combine(ThumbsDir, "history.json"); } }
    private const int HistoryCacheVersion = 2;

    private static JArray LoadHistoryCache(out string date, out int version)
    {
      date = ""; version = 0;
      try
      {
        if (!File.Exists(HistoryCacheFile)) return null;
        var root = JObject.Parse(File.ReadAllText(HistoryCacheFile));
        date = (root["date"] ?? "").ToString();
        version = root["v"] != null ? (int)root["v"] : 1;
        return root["years"] as JArray;
      }
      catch (Exception) { return null; }
    }

    private struct Stats { public double Min, Max, Mean; }

    private static Stats StatsOf(JToken arrTok)
    {
      var st = new Stats { Min = double.NaN, Max = double.NaN, Mean = double.NaN };
      var arr = arrTok as JArray;
      if (arr == null) return st;
      double sum = 0; int n = 0; double mn = double.MaxValue, mx = double.MinValue;
      foreach (JToken t in arr)
      {
        double v = Val(t);
        if (double.IsNaN(v)) continue;
        sum += v; n++;
        if (v < mn) mn = v;
        if (v > mx) mx = v;
      }
      if (n > 0) { st.Min = mn; st.Max = mx; st.Mean = sum / n; }
      return st;
    }

    private static JArray FetchHistory(WeatherLocation loc, out string date)
    {
      DateTime today = DateTime.Now.Date;
      date = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
      var arr = new JArray();
      for (int k = 0; k < 5; k++)
      {
        int year = today.Year - 1 - k;
        int day = Math.Min(today.Day, DateTime.DaysInMonth(year, today.Month));
        string d = new DateTime(year, today.Month, day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var entry = new JObject();
        entry["year"] = year;
        entry["month"] = today.Month;
        entry["day"] = day;
        try
        {
          string url = string.Format(CultureInfo.InvariantCulture,
            "https://archive-api.open-meteo.com/v1/archive?latitude={0:0.####}&longitude={1:0.####}&start_date={2}&end_date={2}" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_sum,wind_speed_10m_max" +
            "&hourly=relative_humidity_2m,pressure_msl,wind_speed_10m&timezone=auto&wind_speed_unit=ms",
            loc.Latitude, loc.Longitude, d);
          string body = GetStringWithRedirects(url);
          JObject root = JObject.Parse(body);
          JToken daily = root["daily"];
          if (daily == null || daily["time"] == null || ((JArray)daily["time"]).Count == 0)
          {
            Log.Info("WorldWeather: history {0} empty", d);
            continue;
          }
          entry["code"] = daily["weather_code"] != null ? daily["weather_code"][0] : null;
          entry["tmax"] = daily["temperature_2m_max"] != null ? daily["temperature_2m_max"][0] : null;
          entry["tmin"] = daily["temperature_2m_min"] != null ? daily["temperature_2m_min"][0] : null;
          entry["precip"] = daily["precipitation_sum"] != null ? daily["precipitation_sum"][0] : null;
          entry["wind"] = daily["wind_speed_10m_max"] != null ? daily["wind_speed_10m_max"][0] : null;
          JObject hourly = root["hourly"] as JObject;
          if (hourly != null)
          {
            Stats h = StatsOf(hourly["relative_humidity_2m"]);
            Stats p = StatsOf(hourly["pressure_msl"]);
            Stats w = StatsOf(hourly["wind_speed_10m"]);
            if (!double.IsNaN(h.Mean)) entry["humMean"] = h.Mean;
            if (!double.IsNaN(p.Mean)) { entry["pMean"] = p.Mean; entry["pMax"] = p.Max; entry["pMin"] = p.Min; }
            if (!double.IsNaN(w.Min)) entry["wMin"] = w.Min;
          }
          arr.Add(entry);
        }
        catch (Exception ex)
        {
          Log.Error("WorldWeather: history {0} failed: {1}", d, ex.Message);
        }
      }
      return arr;
    }

    private static double Val(JToken t)
    {
      if (t == null || t.Type == JTokenType.Null) return double.NaN;
      try { return Convert.ToDouble(((JValue)t).Value, CultureInfo.InvariantCulture); }
      catch (Exception) { return double.NaN; }
    }

    private static void PublishHistory(WeatherSnapshot snap, WeatherLocation loc, WeatherConfig cfg)
    {
      JArray years = null;
      string date;
      int ver;
      try
      {
        years = LoadHistoryCache(out date, out ver);
        if (years == null || ver < HistoryCacheVersion || date != DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
        {
          years = FetchHistory(loc, out date);
          try
          {
            Directory.CreateDirectory(ThumbsDir);
            var root = new JObject();
            root["v"] = HistoryCacheVersion;
            root["date"] = date;
            root["years"] = years;
            File.WriteAllText(HistoryCacheFile, root.ToString());
          }
          catch (Exception ex) { Log.Error("WorldWeather: history cache write failed: {0}", ex.Message); }
        }
      }
      catch (Exception ex)
      {
        Log.Error("WorldWeather: history failed: {0}", ex.Message);
        years = new JArray();
      }

      int n = years != null ? years.Count : 0;
      Set("HistoryYearCount", n.ToString(CultureInfo.InvariantCulture));
      Set("HistoryYearProvider", n > 0 ? "Open-Meteo Archive" : "");
      Set("HistoryDayProvider", n > 0 ? "Open-Meteo Archive" : "");
      double sumMax = 0, sumMin = 0, recMax = double.MinValue, recMin = double.MaxValue;
      int cnt = 0, recMaxYear = 0, recMinYear = 0;
      var labels = new List<string>();
      var maxArr = new List<double>();
      var minArr = new List<double>();
      var humArr = new List<double>();
      var presArr = new List<double>();
      for (int i = 0; i < 5; i++)
      {
        string p = "HistoryYear" + i.ToString(CultureInfo.InvariantCulture);
        if (i < n)
        {
          JObject e = (JObject)years[i];
          int year = (int)e["year"];
          int month = (int)e["month"];
          int day = (int)e["day"];
          DateTime d = new DateTime(year, month, day);
          int code = (int)Val(e["code"]);
          double tmax = Val(e["tmax"]), tmin = Val(e["tmin"]);
          Set(p + "Year", year.ToString(CultureInfo.InvariantCulture));
          Set(p + "Date", d.ToString("dd.MM.", CultureInfo.InvariantCulture));
          Set(p + "Day", Lang.DayName(d));
          Set(p + "Condition", Wmo.Condition(code));
          Set(p + "IconImage", WeatherTags.IconPath(cfg.IconCollection, Wmo.Icon(code, true)));
          Set(p + "MaxTemperature", WeatherTags.Temp(loc, tmax));
          Set(p + "MinTemperature", WeatherTags.Temp(loc, tmin));
          Set(p + "Precipitation", WeatherTags.Precip(loc, Val(e["precip"])));
          Set(p + "MaxWindSpeed", WeatherTags.Wind(loc, Val(e["wind"])));
          Set(p + "MinWindSpeed", WeatherTags.Wind(loc, Val(e["wMin"])));
          Set(p + "MinPressure", WeatherTags.Pressure(loc, Val(e["pMin"])));
          Set(p + "MaxPressure", WeatherTags.Pressure(loc, Val(e["pMax"])));
          Set(p + "MinMaxPressure", WeatherTags.Pressure(loc, Val(e["pMean"])));
          labels.Add(year.ToString(CultureInfo.InvariantCulture));
          maxArr.Add(tmax); minArr.Add(tmin);
          humArr.Add(Val(e["humMean"])); presArr.Add(Val(e["pMean"]));
          if (!double.IsNaN(tmax)) { sumMax += tmax; recMax = Math.Max(recMax, tmax); if (recMax == tmax) recMaxYear = year; }
          if (!double.IsNaN(tmin)) { sumMin += tmin; recMin = Math.Min(recMin, tmin); if (recMin == tmin) recMinYear = year; }
          cnt++;
        }
        else
        {
          foreach (string s2 in new[] { "Year", "Date", "Day", "Condition", "IconImage", "MaxTemperature", "MinTemperature",
                                        "Precipitation", "MaxWindSpeed", "MinWindSpeed", "MinPressure", "MaxPressure", "MinMaxPressure" })
            Set(p + s2, "");
        }
      }
      if (cnt > 0)
      {
        Set("HistoryDayAverageMaxTemperature", WeatherTags.Temp(loc, sumMax / cnt));
        Set("HistoryDayAverageMinTemperature", WeatherTags.Temp(loc, sumMin / cnt));
        Set("HistoryDayRecordMaxTemperature", WeatherTags.Temp(loc, recMax));
        Set("HistoryDayRecordMaxTemperatureYear", recMaxYear.ToString(CultureInfo.InvariantCulture));
        Set("HistoryDayRecordMinTemperature", WeatherTags.Temp(loc, recMin));
        Set("HistoryDayRecordMinTemperatureYear", recMinYear.ToString(CultureInfo.InvariantCulture));
        Set("HistoryYearTemperatureChart", Charts.HistoryChart("chart-history.png", labels.ToArray(), maxArr.ToArray(), minArr.ToArray(), "°C"));
        Set("HistoryYearHumidityChart", AnyValue(humArr) ? Charts.HistoryChart("chart-history-humidity.png", labels.ToArray(), humArr.ToArray(), "%") : "");
        Set("HistoryYearPressureChart", AnyValue(presArr) ? Charts.HistoryChart("chart-history-pressure.png", labels.ToArray(), presArr.ToArray(), " hPa") : "");
      }
      else
      {
        foreach (string t in new[] { "HistoryDayAverageMaxTemperature", "HistoryDayAverageMinTemperature", "HistoryDayRecordMaxTemperature",
                                     "HistoryDayRecordMaxTemperatureYear", "HistoryDayRecordMinTemperature", "HistoryDayRecordMinTemperatureYear",
                                     "HistoryYearTemperatureChart", "HistoryYearHumidityChart", "HistoryYearPressureChart" })
          Set(t, "");
      }
    }

    private static bool AnyValue(List<double> values)
    {
      foreach (double v in values) if (!double.IsNaN(v)) return true;
      return false;
    }

    private static void PublishCharts(WeatherSnapshot snap, WeatherLocation loc)
    {
      Set("ForecastDayTemperatureChart", Charts.DayChart(snap, loc));
      Set("ForecastHourTemperatureChart", Charts.HourChart(snap, loc));
    }

    #endregion

    public static void Publish(WeatherSnapshot snap, WeatherLocation loc, WeatherConfig cfg)
    {
      Lang.Init(cfg.Language);
      Charts.Theme = cfg.ChartTheme;
      PublishTranslations();
      PublishLocation(snap, loc);
      PublishTodayExtras(snap, loc);
      PublishAstronomy(snap, loc);
      PublishCalendar(cfg);
      PublishImages(snap, loc, cfg);
      PublishFeeds(cfg);
      PublishHistory(snap, loc, cfg);
      PublishCharts(snap, loc);
    }
  }
}
