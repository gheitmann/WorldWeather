using System;
using System.Globalization;
using System.IO;
using MediaPortal.Configuration;
using MediaPortal.GUI.Library;

namespace WorldWeather
{
  /// <summary>WMO-Codes -> Wettertext + Icon-Nummern (AccuWeather-Stil 0..47, kompatibel zu den World-Weather-Icon-Sets).</summary>
  public static class Wmo
  {
    public static string Condition(int code)
    {
      return Lang.Condition(code);
    }

    public static string ConditionEn(int code)
    {
      switch (code)
      {
        case 0: return "Clear sky";
        case 1: return "Mainly clear";
        case 2: return "Partly cloudy";
        case 3: return "Overcast";
        case 45: return "Fog";
        case 48: return "Depositing rime fog";
        case 51: return "Light drizzle";
        case 53: return "Moderate drizzle";
        case 55: return "Dense drizzle";
        case 56: return "Light freezing drizzle";
        case 57: return "Dense freezing drizzle";
        case 61: return "Slight rain";
        case 63: return "Moderate rain";
        case 65: return "Heavy rain";
        case 66: return "Light freezing rain";
        case 67: return "Heavy freezing rain";
        case 71: return "Slight snow fall";
        case 73: return "Moderate snow fall";
        case 75: return "Heavy snow fall";
        case 77: return "Snow grains";
        case 80: return "Slight rain showers";
        case 81: return "Moderate rain showers";
        case 82: return "Violent rain showers";
        case 85: return "Slight snow showers";
        case 86: return "Heavy snow showers";
        case 95: return "Thunderstorm";
        case 96: return "Thunderstorm with slight hail";
        case 99: return "Thunderstorm with heavy hail";
        default: return "Unknown";
      }
    }

    public static int DayIcon(int code)
    {
      switch (code)
      {
        case 0: return 32;
        case 1: return 34;
        case 2: return 30;
        case 3: return 26;
        case 45: return 20;
        case 48: return 20;
        case 51: return 9;
        case 53: return 9;
        case 55: return 9;
        case 56: return 8;
        case 57: return 8;
        case 61: return 11;
        case 63: return 11;
        case 65: return 12;
        case 66: return 10;
        case 67: return 10;
        case 71: return 13;
        case 73: return 14;
        case 75: return 16;
        case 77: return 14;
        case 80: return 11;
        case 81: return 12;
        case 82: return 12;
        case 85: return 14;
        case 86: return 16;
        case 95: return 4;
        case 96: return 4;
        case 99: return 4;
        default: return 26;
      }
    }

    /// <summary>Tag/Nacht-Variante wie in den World-Weather-Icon-Sets (32->31, 34->33, 30->29, 28->27).</summary>
    public static int Icon(int code, bool isDay)
    {
      int ic = DayIcon(code);
      if (!isDay)
      {
        switch (ic)
        {
          case 32: return 31;
          case 34: return 33;
          case 30: return 29;
          case 28: return 27;
        }
      }
      return ic;
    }
  }

  public static class WeatherTags
  {
    private static readonly string[] Compass =
    {
      "north", "northnortheast", "northeast", "eastnortheast", "east", "eastsoutheast", "southeast", "southsoutheast",
      "south", "southsouthwest", "southwest", "westsouthwest", "west", "westnorthwest", "northwest", "northnorthwest"
    };

    private static readonly string[] CompassShort = { "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW" };

    private static string Set(string tag, string value)
    {
      GUIPropertyManager.SetProperty("#WorldWeather." + tag, value ?? "");
      return value ?? "";
    }

    private static string SkinDir
    {
      get
      {
        try { return Config.GetSubFolder(Config.Dir.Skin, Config.SkinName); }
        catch (Exception) { return ""; }
      }
    }

    public static string IconPath(string collection, int icon)
    {
      string skin = SkinDir;
      if (string.IsNullOrEmpty(skin)) return "";
      string col = string.IsNullOrEmpty(collection) ? "Default" : collection;
      string[] candidates =
      {
        Path.Combine(skin, "Media", "WorldWeather", "Condition", col, "high", icon + ".png"),
        Path.Combine(skin, "Media", "WorldWeather", "Condition", col, "High", icon + ".png"),
        Path.Combine(skin, "Media", "WorldWeather", "Condition", "Default", "high", icon + ".png"),
        Path.Combine(skin, "Media", "Weather", "128x128", icon + ".png"),
        Path.Combine(skin, "Media", "weather", "128x128", icon + ".png")
      };
      foreach (string c in candidates)
      {
        if (File.Exists(c)) return c;
      }
      return "";
    }

    public static string WindDirectionImage(int degree)
    {
      if (degree < 0) return "";
      string skin = SkinDir;
      if (string.IsNullOrEmpty(skin)) return "";
      string name = Compass[CompassIndex(degree)];
      string p = Path.Combine(skin, "Media", "WorldWeather", "Condition", name + ".png");
      return File.Exists(p) ? p : "";
    }

    /// <summary>Trend-Richtung fuer die Stunden-Icons der Skins: up/down/constant (leer bei fehlenden Werten).</summary>
    public static string TrendName(double current, double previous)
    {
      if (double.IsNaN(current) || double.IsNaN(previous)) return "";
      if (current > previous + 0.001) return "up";
      if (current < previous - 0.001) return "down";
      return "constant";
    }

    /// <summary>Skin-Textur zum Trend (Media\WorldWeather\Condition\up|down|constant.png), leer wenn die Haut sie nicht mitbringt.</summary>
    public static string TrendImage(double current, double previous)
    {
      string name = TrendName(current, previous);
      if (name == "") return "";
      string skin = SkinDir;
      if (string.IsNullOrEmpty(skin)) return "";
      string p = Path.Combine(skin, "Media", "WorldWeather", "Condition", name + ".png");
      return File.Exists(p) ? p : "";
    }

    private static int CompassIndex(int degree)
    {
      int d = ((degree % 360) + 360) % 360;
      return (int)Math.Round(d / 22.5) % 16;
    }

    public static string Temp(WeatherLocation loc, double celsius)
    {
      if (double.IsNaN(celsius)) return "";
      return ((int)Math.Round(celsius, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture) + "°C";
    }

    public static string Wind(WeatherLocation loc, double meterPerSecond)
    {
      if (double.IsNaN(meterPerSecond)) return "";
      switch (loc.Wind)
      {
        case WindUnit.Ms: return meterPerSecond.ToString("0", CultureInfo.InvariantCulture) + " m/s";
        case WindUnit.Mph: return (meterPerSecond * 2.237).ToString("0", CultureInfo.InvariantCulture) + " mph";
        case WindUnit.Kts: return (meterPerSecond * 1.944).ToString("0", CultureInfo.InvariantCulture) + " kts";
        default: return (meterPerSecond * 3.6).ToString("0", CultureInfo.InvariantCulture) + " km/h";
      }
    }

    public static string Pressure(WeatherLocation loc, double hPa)
    {
      if (double.IsNaN(hPa)) return "";
      if (loc.Pressure == PressureUnit.Mmhg) return (hPa * 0.75).ToString("0", CultureInfo.InvariantCulture) + " mmHg";
      return hPa.ToString("0", CultureInfo.InvariantCulture) + " hPa";
    }

    public static string Precip(WeatherLocation loc, double mm)
    {
      if (double.IsNaN(mm)) return "";
      if (loc.Precipitation == PrecipitationUnit.Inch) return (mm * 0.03937).ToString("0.00", CultureInfo.InvariantCulture) + " in";
      return mm.ToString("0.00", CultureInfo.InvariantCulture) + " mm";
    }

    /// <summary>Veroeffentlicht die Kern-Properties (#WorldWeather.*) aus einem Open-Meteo-Snapshot.</summary>
    public static void Publish(WeatherSnapshot snap, WeatherLocation loc, WeatherConfig cfg)
    {
      Set("Location", loc.Name);
      Set("Provider", "Open-Meteo");
      Set("ForecastProvider", "Open-Meteo");
      Set("RefreshTime", snap.RetrievedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));

      WeatherNow now = snap.Now;
      if (now != null)
      {
        int icon = Wmo.Icon(now.WeatherCode, now.IsDay);
        Set("TodayTemperature", Temp(loc, now.Temperature));
        Set("TodayTemperatureFeelsLike", Temp(loc, now.FeelsLike));
        Set("TodayCondition", Wmo.Condition(now.WeatherCode));
        Set("TodayIconNumber", icon.ToString(CultureInfo.InvariantCulture));
        Set("TodayIconImage", IconPath(cfg.IconCollection, icon));
        Set("TodayIconNumberV2", icon.ToString(CultureInfo.InvariantCulture));
        Set("TodayIconImageV2", IconPath(cfg.IconCollection, icon));
        Set("TodayHumidity", now.Humidity >= 0 ? now.Humidity + "%" : "");
        Set("TodayPressure", Pressure(loc, now.Pressure));
        Set("TodayBarometricPressure", Pressure(loc, now.SurfacePressure));
        Set("TodayDewPoint", Temp(loc, now.DewPoint));
        Set("TodayPrecipitation", Precip(loc, now.Precipitation));
        Set("TodayWindSpeed", Wind(loc, now.WindSpeed));
        Set("TodayCloudCoverage", now.CloudCover >= 0 ? now.CloudCover + "%" : "");
        if (now.WindDirection >= 0)
        {
          int ci = CompassIndex(now.WindDirection);
          Set("TodayWindDirection", CompassShort[ci]);
          Set("TodayWindDirectionDegree", now.WindDirection.ToString(CultureInfo.InvariantCulture));
          Set("TodayWindDirectionImage", WindDirectionImage(now.WindDirection));
        }
      }

      for (int i = 0; i < 7; i++)
      {
        string p = "ForecastDay" + i.ToString(CultureInfo.InvariantCulture);
        if (i < snap.Days.Count)
        {
          DayItem d = snap.Days[i];
          int icon = Wmo.Icon(d.WeatherCode, true);
          Set(p + "Day", Lang.DayName(d.Date));
          Set(p + "Date", d.Date.ToString("dd.MM.", CultureInfo.InvariantCulture));
          Set(p + "High", Temp(loc, d.TempMax));
          Set(p + "Low", Temp(loc, d.TempMin));
          Set(p + "Condition", Wmo.Condition(d.WeatherCode));
          Set(p + "IconNumber", icon.ToString(CultureInfo.InvariantCulture));
          Set(p + "IconImage", IconPath(cfg.IconCollection, icon));
        }
        else
        {
          Set(p + "Day", ""); Set(p + "Date", ""); Set(p + "High", ""); Set(p + "Low", "");
          Set(p + "Condition", ""); Set(p + "IconNumber", ""); Set(p + "IconImage", "");
        }
      }

      for (int i = 0; i < 16; i++)
      {
        string p = "ForecastHour" + i.ToString(CultureInfo.InvariantCulture);
        if (i < snap.Hours.Count)
        {
          HourItem h = snap.Hours[i];
          int icon = Wmo.Icon(h.WeatherCode, true);
          Set(p + "StartTime", h.Time.ToString("HH:mm", CultureInfo.InvariantCulture));
          Set(p + "StartDate", h.Time.ToString("dd.MM.", CultureInfo.InvariantCulture));
          Set(p + "StartDay", Lang.DayName(h.Time));
          Set(p + "Temperature", Temp(loc, h.Temperature));
          Set(p + "Condition", Wmo.Condition(h.WeatherCode));
          Set(p + "IconNumber", icon.ToString(CultureInfo.InvariantCulture));
          Set(p + "IconImage", IconPath(cfg.IconCollection, icon));
          Set(p + "Humidity", h.Humidity >= 0 ? h.Humidity + "%" : "");
          Set(p + "Pressure", Pressure(loc, h.Pressure));
          Set(p + "Precipitation", Precip(loc, h.Precipitation));
          Set(p + "CloudCoverage", h.CloudCover >= 0 ? h.CloudCover + "%" : "");
          Set(p + "WindSpeed", Wind(loc, h.WindSpeed));
          double prevTemp = (i == 0) ? (snap.Now != null ? snap.Now.Temperature : double.NaN) : snap.Hours[i - 1].Temperature;
          double prevPres = (i == 0) ? (snap.Now != null ? snap.Now.Pressure : double.NaN) : snap.Hours[i - 1].Pressure;
          int prevHum = (i == 0) ? (snap.Now != null ? snap.Now.Humidity : -1) : snap.Hours[i - 1].Humidity;
          double prevPrecip = (i == 0) ? (snap.Now != null ? snap.Now.Precipitation : double.NaN) : snap.Hours[i - 1].Precipitation;
          Set(p + "TemperatureImage", TrendImage(h.Temperature, prevTemp));
          Set(p + "PressureImage", TrendImage(h.Pressure, prevPres));
          Set(p + "HumidityImage", h.Humidity >= 0 && prevHum >= 0 ? TrendImage(h.Humidity, prevHum) : "");
          Set(p + "PrecipitationImage", TrendImage(h.Precipitation, prevPrecip));
          if (h.WindDirection >= 0)
          {
            int ci = CompassIndex(h.WindDirection);
            Set(p + "WindDirection", CompassShort[ci]);
            Set(p + "WindDirectionDegree", h.WindDirection.ToString(CultureInfo.InvariantCulture));
            Set(p + "WindDirectionImage", WindDirectionImage(h.WindDirection));
          }
          else { Set(p + "WindDirection", ""); Set(p + "WindDirectionDegree", ""); Set(p + "WindDirectionImage", ""); }
        }
        else
        {
          foreach (string suffix in new[] { "StartTime", "StartDate", "StartDay", "Temperature", "Condition", "IconNumber", "IconImage",
                                            "Humidity", "Pressure", "Precipitation", "CloudCoverage", "WindSpeed", "WindDirection", "WindDirectionDegree", "WindDirectionImage",
                                            "TemperatureImage", "PressureImage", "HumidityImage", "PrecipitationImage" })
            Set(p + suffix, "");
        }
      }
    }
  }
}
