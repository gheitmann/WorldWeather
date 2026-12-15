using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using Newtonsoft.Json.Linq;

namespace WorldWeather
{
  /// <summary>OpenWeatherMap-Provider (API 2.5, eigener API-Key): https://openweathermap.org/api</summary>
  public static class OpenWeather
  {
    private static readonly HttpClient Http = Create();

    private static HttpClient Create()
    {
      var c = new HttpClient();
      c.Timeout = TimeSpan.FromSeconds(30);
      c.DefaultRequestHeaders.UserAgent.ParseAdd("MediaPortal-WorldWeather/1.0 (OpenWeatherMap client)");
      return c;
    }

    public static string BuildCurrentUrl(WeatherLocation loc, string apiKey)
    {
      return string.Format(CultureInfo.InvariantCulture,
        "https://api.openweathermap.org/data/2.5/weather?lat={0:0.####}&lon={1:0.####}&appid={2}&units=metric&lang=en",
        loc.Latitude, loc.Longitude, Uri.EscapeDataString(apiKey ?? ""));
    }

    public static string BuildForecastUrl(WeatherLocation loc, string apiKey)
    {
      return string.Format(CultureInfo.InvariantCulture,
        "https://api.openweathermap.org/data/2.5/forecast?lat={0:0.####}&lon={1:0.####}&appid={2}&units=metric&lang=en",
        loc.Latitude, loc.Longitude, Uri.EscapeDataString(apiKey ?? ""));
    }

    public static WeatherSnapshot Fetch(WeatherLocation loc, string apiKey)
    {
      if (string.IsNullOrWhiteSpace(apiKey))
        throw new Exception("OpenWeatherMap API key missing (MediaPortal Configuration > Plugins > World Weather)");
      string cur = Http.GetStringAsync(BuildCurrentUrl(loc, apiKey)).GetAwaiter().GetResult();
      string fc = Http.GetStringAsync(BuildForecastUrl(loc, apiKey)).GetAwaiter().GetResult();
      return Parse(cur, fc);
    }

    private static double D(JToken t)
    {
      if (t == null || t.Type == JTokenType.Null) return double.NaN;
      try { return Convert.ToDouble(((JValue)t).Value, CultureInfo.InvariantCulture); }
      catch (Exception) { return double.NaN; }
    }

    private static int I(JToken t, int fallback)
    {
      if (t == null || t.Type == JTokenType.Null) return fallback;
      try { return Convert.ToInt32(((JValue)t).Value, CultureInfo.InvariantCulture); }
      catch (Exception) { return fallback; }
    }

    private static DateTime LocalFromUnix(JToken seconds, int offsetSeconds)
    {
      long s = 0;
      if (seconds != null && long.TryParse(seconds.ToString(), out s) && s > 0)
        return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(s + offsetSeconds);
      return DateTime.MinValue;
    }

    private static string Iso(DateTime d)
    {
      return d == DateTime.MinValue ? "" : d.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
    }

    /// <summary>OpenWeatherMap-Condition-ID (200..804) auf einen WMO-Code abbilden.</summary>
    public static int ToWmo(int id)
    {
      if (id == 200 || id == 201 || id == 202 || id == 210 || id == 211 || id == 212 || id == 221 || id == 230 || id == 231 || id == 232)
        return (id == 221 || id == 211 || id == 212 || id == 232) ? 96 : 95;
      if (id >= 300 && id < 400)
      {
        if (id <= 301) return 51;
        if (id <= 310) return 53;
        return 55;
      }
      if (id >= 500 && id < 600)
      {
        if (id == 511) return 66; // freezing rain
        if (id == 520 || id == 521) return 80;
        if (id == 522 || id == 531) return 81;
        if (id == 504) return 65;
        if (id == 502 || id == 503) return 63;
        return 61; // 500, 501
      }
      if (id >= 600 && id < 700)
      {
        if (id == 600) return 71;
        if (id == 601) return 73;
        if (id == 602) return 75;
        if (id >= 611 && id <= 616) return 66;
        if (id == 620 || id == 621) return 85;
        if (id == 622) return 86;
        return 71;
      }
      if (id >= 700 && id < 800)
      {
        if (id == 781) return 99;
        if (id == 741) return 48;
        return 45;
      }
      if (id == 800) return 0;
      if (id == 801) return 1;
      if (id == 802 || id == 803) return 2;
      if (id == 804) return 3;
      return -1;
    }

    private static int Code(JToken weatherArray)
    {
      var arr = weatherArray as JArray;
      if (arr == null || arr.Count == 0) return -1;
      return ToWmo(I(arr[0]["id"], -1));
    }

    private static double DewPoint(double tempC, int humidity)
    {
      if (double.IsNaN(tempC) || humidity <= 0) return double.NaN;
      const double a = 17.62, b = 243.12;
      double gamma = Math.Log(humidity / 100.0) + a * tempC / (b + tempC);
      return b * gamma / (a - gamma);
    }

    public static WeatherSnapshot Parse(string currentJson, string forecastJson)
    {
      var cur = JObject.Parse(currentJson);
      var fc = JObject.Parse(forecastJson);
      var snap = new WeatherSnapshot();
      int tz = I(cur["timezone"], 0);
      snap.UtcOffsetSeconds = tz;
      snap.RetrievedAt = DateTime.Now;
      TimeSpan off = TimeSpan.FromSeconds(tz);
      snap.TimeZone = (off >= TimeSpan.Zero ? "UTC+" : "UTC-") + off.Duration().ToString(@"hh\:mm", CultureInfo.InvariantCulture);

      DateTime nowLocal = LocalFromUnix(cur["dt"], tz);
      if (nowLocal == DateTime.MinValue) nowLocal = DateTime.Now;
      DateTime rise = LocalFromUnix(cur["sys"] != null ? cur["sys"]["sunrise"] : null, tz);
      DateTime set = LocalFromUnix(cur["sys"] != null ? cur["sys"]["sunset"] : null, tz);

      var now = new WeatherNow();
      now.Time = nowLocal;
      JToken main = cur["main"] ?? new JObject();
      JToken wind = cur["wind"] ?? new JObject();
      JToken clouds = cur["clouds"];
      now.Temperature = D(main["temp"]);
      now.FeelsLike = D(main["feels_like"]);
      now.Humidity = I(main["humidity"], -1);
      now.DewPoint = DewPoint(now.Temperature, now.Humidity);
      now.Pressure = D(main["pressure"]);
      now.WindSpeed = D(wind["speed"]);
      now.WindDirection = I(wind["deg"], -1);
      now.WindGusts = D(wind["gust"]);
      now.CloudCover = clouds != null ? I(clouds["all"], -1) : -1;
      now.WeatherCode = Code(cur["weather"]);
      JToken rain = cur["rain"] ?? cur["snow"];
      now.Precipitation = rain != null ? D(rain["1h"] != null ? rain["1h"] : rain["3h"]) : double.NaN;
      var w0 = cur["weather"] as JArray;
      string icon = (w0 != null && w0.Count > 0 && w0[0]["icon"] != null) ? w0[0]["icon"].ToString() : "";
      now.IsDay = !icon.EndsWith("n", StringComparison.OrdinalIgnoreCase);
      snap.Now = now;
      snap.VisibilityNow = D(cur["visibility"]);
      if (double.IsNaN(snap.VisibilityNow)) snap.VisibilityNow = double.NaN;

      // Stunden: 3-h-Forecast in 16 Stunden-Slots (naechster Eintrag zu jeder Stunde)
      var list = fc["list"] as JArray;
      var entries = new List<JObject>();
      if (list != null)
        foreach (JToken t in list)
        {
          var o = t as JObject;
          if (o != null) entries.Add(o);
        }
      DateTime hour0 = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, 0, 0);
      for (int h = 0; h < 16; h++)
      {
        DateTime target = hour0.AddHours(h);
        if (h == 0)
        {
          var hi = new HourItem();
          hi.Time = target;
          hi.Temperature = now.Temperature;
          hi.Humidity = now.Humidity;
          hi.PrecipProbability = -1;
          hi.Precipitation = now.Precipitation;
          hi.WeatherCode = now.WeatherCode;
          hi.CloudCover = now.CloudCover;
          hi.Pressure = now.Pressure;
          hi.WindSpeed = now.WindSpeed;
          hi.WindDirection = now.WindDirection;
          hi.Visibility = snap.VisibilityNow;
          snap.Hours.Add(hi);
          continue;
        }
        JObject best = null;
        double bestDiff = double.MaxValue;
        foreach (JObject e in entries)
        {
          DateTime et = LocalFromUnix(e["dt"], tz);
          double diff = Math.Abs((et - target).TotalMinutes);
          if (diff < bestDiff) { bestDiff = diff; best = e; }
        }
        if (best == null || bestDiff > 600) continue;
        var item = new HourItem();
        item.Time = target;
        JToken m = best["main"] ?? new JObject();
        JToken w = best["wind"] ?? new JObject();
        item.Temperature = D(m["temp"]);
        item.Humidity = I(m["humidity"], -1);
        item.PrecipProbability = I(best["pop"], -1) < 0 ? -1 : (int)Math.Round(I(best["pop"], 0) * 100.0);
        JToken pr = best["rain"] ?? best["snow"];
        item.Precipitation = pr != null ? D(pr["3h"]) / 3.0 : double.NaN;
        item.WeatherCode = Code(best["weather"]);
        item.CloudCover = best["clouds"] != null ? I(best["clouds"]["all"], -1) : -1;
        item.Pressure = D(m["pressure"]);
        item.WindSpeed = D(w["speed"]);
        item.WindDirection = I(w["deg"], -1);
        item.Visibility = double.NaN;
        snap.Hours.Add(item);
      }

      // Tage: Forecast-Eintraege nach lokalem Datum gruppieren
      var dayMap = new Dictionary<string, DayItem>();
      var dayOrder = new List<string>();
      foreach (JObject e in entries)
      {
        DateTime et = LocalFromUnix(e["dt"], tz);
        if (et == DateTime.MinValue) continue;
        string key = et.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        DayItem d;
        if (!dayMap.TryGetValue(key, out d))
        {
          d = new DayItem();
          d.Date = et.Date;
          d.TempMax = double.MinValue;
          d.TempMin = double.MaxValue;
          d.PrecipitationSum = 0;
          dayMap[key] = d;
          dayOrder.Add(key);
        }
        JToken m = e["main"] ?? new JObject();
        double tmax = D(m["temp_max"]), tmin = D(m["temp_min"]);
        if (double.IsNaN(tmax)) tmax = D(m["temp"]);
        if (double.IsNaN(tmin)) tmin = D(m["temp"]);
        if (!double.IsNaN(tmax) && tmax > d.TempMax) d.TempMax = tmax;
        if (!double.IsNaN(tmin) && tmin < d.TempMin) d.TempMin = tmin;
        JToken pr = e["rain"] ?? e["snow"];
        if (pr != null && pr["3h"] != null) d.PrecipitationSum += D(pr["3h"]);
        int hh = et.Hour;
        if (hh >= 11 && hh <= 14)
        {
          int c = Code(e["weather"]);
          if (c >= 0) d.WeatherCode = c;
        }
      }
      // heute sicherstellen und aktuelle Werte einrechnen
      string todayKey = nowLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
      DayItem today;
      if (!dayMap.TryGetValue(todayKey, out today))
      {
        today = new DayItem();
        today.Date = nowLocal.Date;
        today.TempMax = double.MinValue;
        today.TempMin = double.MaxValue;
        dayMap[todayKey] = today;
        dayOrder.Insert(0, todayKey);
      }
      if (today.TempMax == double.MinValue) today.TempMax = now.Temperature; else today.TempMax = Math.Max(today.TempMax, now.Temperature);
      if (today.TempMin == double.MaxValue) today.TempMin = now.Temperature; else today.TempMin = Math.Min(today.TempMin, now.Temperature);
      if (today.WeatherCode < 0) today.WeatherCode = now.WeatherCode;
      today.Sunrise = Iso(rise);
      today.Sunset = Iso(set);
      foreach (string key in dayOrder)
      {
        DayItem d = dayMap[key];
        if (d.WeatherCode < 0) d.WeatherCode = 0;
        snap.Days.Add(d);
        if (snap.Days.Count >= 7) break;
      }
      return snap;
    }
  }

  /// <summary>Waehlt den konfigurierten Wetter-Provider.</summary>
  public static class WeatherProvider
  {
    public static WeatherSnapshot Fetch(WeatherConfig cfg, WeatherLocation loc)
    {
      if (string.Equals(cfg.Provider, "OpenWeatherMap", StringComparison.OrdinalIgnoreCase))
        return OpenWeather.Fetch(loc, cfg.OpenWeatherApiKey);
      return OpenMeteo.Fetch(loc);
    }
  }
}
