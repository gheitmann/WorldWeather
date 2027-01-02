using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using Newtonsoft.Json.Linq;

namespace WorldWeather
{
  public class WeatherNow
  {
    public DateTime Time;
    public double Temperature;
    public double FeelsLike;
    public int Humidity = -1;
    public double DewPoint = double.NaN;
    public double Precipitation = double.NaN;
    public int WeatherCode = -1;
    public int CloudCover = -1;
    public double Pressure = double.NaN;
    public double SurfacePressure = double.NaN;
    public double WindSpeed = double.NaN; // m/s
    public int WindDirection = -1;
    public double WindGusts = double.NaN;
    public bool IsDay = true;
  }

  public class HourItem
  {
    public DateTime Time;
    public double Temperature;
    public int Humidity = -1;
    public int PrecipProbability = -1;
    public double Precipitation = double.NaN;
    public int WeatherCode = -1;
    public int CloudCover = -1;
    public double Pressure = double.NaN;
    public double WindSpeed = double.NaN;
    public int WindDirection = -1;
    public double Visibility = double.NaN;
  }

  public class DayItem
  {
    public DateTime Date;
    public int WeatherCode = -1;
    public double TempMax;
    public double TempMin;
    public string Sunrise = "";
    public string Sunset = "";
    public double PrecipitationSum = double.NaN;
    public double UvIndexMax = double.NaN;
    public double DaylightSeconds = double.NaN;
    public double SunshineSeconds = double.NaN;
  }

  public class WeatherSnapshot
  {
    public WeatherNow Now;
    public List<HourItem> Hours = new List<HourItem>();
    public List<DayItem> Days = new List<DayItem>();
    public string TimeZone = "";
    public DateTime RetrievedAt = DateTime.Now;
    public double VisibilityNow = double.NaN;
    public int UtcOffsetSeconds = 0;
  }

  /// <summary>Open-Meteo-Provider (kostenlos, ohne API-Key): https://open-meteo.com/</summary>
  public static class OpenMeteo
  {
    private static readonly HttpClient Http = Create();

    private static HttpClient Create()
    {
      var c = new HttpClient();
      c.Timeout = TimeSpan.FromSeconds(30);
      c.DefaultRequestHeaders.UserAgent.ParseAdd("MediaPortal-WorldWeather/1.0 (Open-Meteo client)");
      return c;
    }

    public static string BuildUrl(WeatherLocation loc)
    {
      string tz = string.IsNullOrEmpty(loc.TimeZone) ? "auto" : loc.TimeZone.Trim();
      if (!WeatherConfig.IsValidTimeZone(tz)) tz = "auto";
      return string.Format(CultureInfo.InvariantCulture,
        "https://api.open-meteo.com/v1/forecast?latitude={0:0.####}&longitude={1:0.####}" +
        "&current=temperature_2m,relative_humidity_2m,apparent_temperature,dew_point_2m,is_day,precipitation,weather_code,cloud_cover,pressure_msl,surface_pressure,wind_speed_10m,wind_direction_10m,wind_gusts_10m" +
        "&hourly=temperature_2m,relative_humidity_2m,precipitation_probability,precipitation,weather_code,cloud_cover,pressure_msl,wind_speed_10m,wind_direction_10m,visibility" +
        "&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,precipitation_sum,uv_index_max,daylight_duration,sunshine_duration" +
        "&timezone={2}&forecast_days=7&wind_speed_unit=ms&temperature_unit=celsius&precipitation_unit=mm",
        loc.Latitude, loc.Longitude, Uri.EscapeDataString(tz));
    }

    public static WeatherSnapshot Fetch(WeatherLocation loc)
    {
      string url = BuildUrl(loc);
      try
      {
        string body = Http.GetStringAsync(url).GetAwaiter().GetResult();
        return Parse(body);
      }
      catch (Exception)
      {
        // Unknown time zone names make Open-Meteo answer with HTTP 400; retry once with "auto".
        if (string.IsNullOrEmpty(loc.TimeZone) || string.Equals(loc.TimeZone.Trim(), "auto", StringComparison.OrdinalIgnoreCase))
          throw;
        var fallback = new WeatherLocation();
        fallback.Name = loc.Name;
        fallback.Latitude = loc.Latitude;
        fallback.Longitude = loc.Longitude;
        fallback.TimeZone = "auto";
        string body = Http.GetStringAsync(BuildUrl(fallback)).GetAwaiter().GetResult();
        return Parse(body);
      }
    }

    private static double ToDouble(JToken t)
    {
      if (t == null || t.Type == JTokenType.Null) return double.NaN;
      try { return Convert.ToDouble(((JValue)t).Value, CultureInfo.InvariantCulture); }
      catch (Exception) { return double.NaN; }
    }

    private static int ToInt(JToken t, int fallback)
    {
      if (t == null || t.Type == JTokenType.Null) return fallback;
      try { return Convert.ToInt32(((JValue)t).Value, CultureInfo.InvariantCulture); }
      catch (Exception) { return fallback; }
    }

    private static DateTime ToTime(JToken t)
    {
      DateTime dt;
      if (t != null && DateTime.TryParse(t.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) return dt;
      return DateTime.MinValue;
    }

    public static WeatherSnapshot Parse(string json)
    {
      var root = JObject.Parse(json);
      var snap = new WeatherSnapshot();
      snap.TimeZone = (root["timezone"] ?? "").ToString();
      snap.UtcOffsetSeconds = ToInt(root["utc_offset_seconds"], 0);
      snap.RetrievedAt = DateTime.Now;

      JToken cur = root["current"];
      if (cur != null)
      {
        var now = new WeatherNow();
        now.Time = ToTime(cur["time"]);
        now.Temperature = ToDouble(cur["temperature_2m"]);
        now.FeelsLike = ToDouble(cur["apparent_temperature"]);
        now.Humidity = ToInt(cur["relative_humidity_2m"], -1);
        now.DewPoint = ToDouble(cur["dew_point_2m"]);
        now.Precipitation = ToDouble(cur["precipitation"]);
        now.WeatherCode = ToInt(cur["weather_code"], -1);
        now.CloudCover = ToInt(cur["cloud_cover"], -1);
        now.Pressure = ToDouble(cur["pressure_msl"]);
        now.SurfacePressure = ToDouble(cur["surface_pressure"]);
        now.WindSpeed = ToDouble(cur["wind_speed_10m"]);
        now.WindDirection = ToInt(cur["wind_direction_10m"], -1);
        now.WindGusts = ToDouble(cur["wind_gusts_10m"]);
        now.IsDay = ToInt(cur["is_day"], 1) != 0;
        snap.Now = now;
      }

      JToken hourly = root["hourly"];
      if (hourly != null)
      {
        JArray times = hourly["time"] as JArray;
        if (times != null)
        {
          DateTime nowHour = snap.Now != null && snap.Now.Time != DateTime.MinValue
            ? new DateTime(snap.Now.Time.Year, snap.Now.Time.Month, snap.Now.Time.Day, snap.Now.Time.Hour, 0, 0)
            : DateTime.Now;
          int start = 0;
          for (int i = 0; i < times.Count; i++)
          {
            if (ToTime(times[i]) >= nowHour) { start = i; break; }
          }
          for (int i = start; i < times.Count && snap.Hours.Count < 16; i++)
          {
            var h = new HourItem();
            h.Time = ToTime(times[i]);
            h.Temperature = ToDouble(hourly["temperature_2m"][i]);
            h.Humidity = ToInt(hourly["relative_humidity_2m"][i], -1);
            h.PrecipProbability = ToInt(hourly["precipitation_probability"][i], -1);
            h.Precipitation = ToDouble(hourly["precipitation"][i]);
            h.WeatherCode = ToInt(hourly["weather_code"][i], -1);
            h.CloudCover = ToInt(hourly["cloud_cover"][i], -1);
            h.Pressure = ToDouble(hourly["pressure_msl"][i]);
            h.WindSpeed = ToDouble(hourly["wind_speed_10m"][i]);
            h.WindDirection = ToInt(hourly["wind_direction_10m"][i], -1);
            h.Visibility = hourly["visibility"] != null ? ToDouble(hourly["visibility"][i]) : double.NaN;
            snap.Hours.Add(h);
            if (snap.Hours.Count == 1) snap.VisibilityNow = h.Visibility;
          }
        }
      }

      JToken daily = root["daily"];
      if (daily != null)
      {
        JArray times = daily["time"] as JArray;
        if (times != null)
        {
          for (int i = 0; i < times.Count && snap.Days.Count < 7; i++)
          {
            var d = new DayItem();
            d.Date = ToTime(times[i]);
            d.WeatherCode = ToInt(daily["weather_code"][i], -1);
            d.TempMax = ToDouble(daily["temperature_2m_max"][i]);
            d.TempMin = ToDouble(daily["temperature_2m_min"][i]);
            d.Sunrise = daily["sunrise"] != null ? daily["sunrise"][i].ToString() : "";
            d.Sunset = daily["sunset"] != null ? daily["sunset"][i].ToString() : "";
            d.PrecipitationSum = ToDouble(daily["precipitation_sum"][i]);
            d.UvIndexMax = ToDouble(daily["uv_index_max"][i]);
            d.DaylightSeconds = daily["daylight_duration"] != null ? ToDouble(daily["daylight_duration"][i]) : double.NaN;
            d.SunshineSeconds = daily["sunshine_duration"] != null ? ToDouble(daily["sunshine_duration"][i]) : double.NaN;
            snap.Days.Add(d);
          }
        }
      }
      return snap;
    }
  }
}
