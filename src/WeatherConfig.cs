using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using MediaPortal.Configuration;

namespace WorldWeather
{
  public enum WindUnit { Kmh, Ms, Mph, Kts }
  public enum PressureUnit { Hpa, Mmhg }
  public enum PrecipitationUnit { Millimeter, Inch }

  public class WeatherLocation
  {
    public string Name = "";
    public double Latitude;
    public double Longitude;
    public string TimeZone = "auto";
    public string Country = "";
    public WindUnit Wind = WindUnit.Kmh;
    public PressureUnit Pressure = PressureUnit.Hpa;
    public PrecipitationUnit Precipitation = PrecipitationUnit.Millimeter;
  }

  public class WeatherImageSlot
  {
    public string Url = "";
    public string Description = "";
  }

  public class WeatherEvent
  {
    public string Date = "";        // "dd.MM." (jahrunabhaengig)
    public string Description = "";
  }

  /// <summary>Konfiguration (%Config%\WorldWeather.xml) des World-Weather-Neubaus.</summary>
  public class WeatherConfig
  {
    public bool Enabled = true;
    public int RefreshMinutes = 30;
    public string IconCollection = "Default";
    public List<WeatherLocation> Locations = new List<WeatherLocation>();
    public int ActiveLocation = 0;
    // Phase 2/3
    public List<WeatherImageSlot> Images = new List<WeatherImageSlot>();
    public List<string> Feeds = new List<string>();
    public List<WeatherEvent> Events = new List<WeatherEvent>();
    public string PictureOfDayUrl = "";
    public string SatelliteUrl = "";
    public string StarrySkyUrl = "";
    public string StarrySkyDescription = "";
    public string ChartTheme = "dark";
    public string Language = "auto";
    public string Provider = "Open-Meteo";
    public string OpenWeatherApiKey = "";

    public static string FileName
    {
      get { return Config.GetFile(Config.Dir.Config, "WorldWeather.xml"); }
    }

    /// <summary>Accepts "auto", "UTC"/"GMT" or a time zone name like "Europe/Berlin".</summary>
    public static bool IsValidTimeZone(string tz)
    {
      if (string.IsNullOrEmpty(tz)) return false;
      tz = tz.Trim();
      if (tz.Equals("auto", StringComparison.OrdinalIgnoreCase)) return true;
      if (tz.Equals("UTC", StringComparison.OrdinalIgnoreCase)) return true;
      if (tz.Equals("GMT", StringComparison.OrdinalIgnoreCase)) return true;
      if (tz.IndexOfAny(new[] { ' ', ',', ';', '\t' }) >= 0) return false;
      return System.Text.RegularExpressions.Regex.IsMatch(tz, @"^[A-Za-z_]+(/[A-Za-z0-9_+\-]+){1,2}$");
    }

    public WeatherLocation Active
    {
      get
      {
        if (Locations.Count == 0) return null;
        int i = ActiveLocation;
        if (i < 0 || i >= Locations.Count) i = 0;
        return Locations[i];
      }
    }

    public static WeatherConfig Load()
    {
      var cfg = new WeatherConfig();
      try
      {
        if (!File.Exists(FileName)) return cfg;
        var doc = new XmlDocument();
        doc.Load(FileName);
        XmlElement root = doc.DocumentElement;
        if (root == null) return cfg;
        cfg.Enabled = ReadBool(root, "Enabled", true);
        cfg.RefreshMinutes = ReadInt(root, "RefreshMinutes", 30, 1, 1440);
        cfg.ActiveLocation = ReadInt(root, "ActiveLocation", 0, 0, 1000);
        cfg.IconCollection = ReadString(root, "IconCollection", "Default");
        cfg.PictureOfDayUrl = ReadString(root, "PictureOfDayUrl", "");
        cfg.SatelliteUrl = ReadString(root, "SatelliteUrl", "");
        cfg.StarrySkyUrl = ReadString(root, "StarrySkyUrl", "");
        cfg.StarrySkyDescription = ReadString(root, "StarrySkyDescription", "");
        cfg.ChartTheme = ReadString(root, "ChartTheme", "dark");
        cfg.Language = ReadString(root, "Language", "auto");
        cfg.Provider = ReadString(root, "Provider", "Open-Meteo");
        cfg.OpenWeatherApiKey = ReadString(root, "OpenWeatherApiKey", "");

        XmlNodeList nodes = root.SelectNodes("Locations/Location");
        if (nodes != null)
        {
          foreach (XmlNode n in nodes)
          {
            var el = n as XmlElement;
            if (el == null) continue;
            var loc = new WeatherLocation();
            loc.Name = el.GetAttribute("Name");
            double.TryParse(el.GetAttribute("Latitude"), NumberStyles.Float, CultureInfo.InvariantCulture, out loc.Latitude);
            double.TryParse(el.GetAttribute("Longitude"), NumberStyles.Float, CultureInfo.InvariantCulture, out loc.Longitude);
            loc.TimeZone = el.GetAttribute("TimeZone");
            if (string.IsNullOrEmpty(loc.TimeZone)) loc.TimeZone = "auto";
            loc.Country = el.GetAttribute("Country");
            loc.Wind = ParseEnum(el.GetAttribute("Wind"), WindUnit.Kmh);
            loc.Pressure = ParseEnum(el.GetAttribute("Pressure"), PressureUnit.Hpa);
            loc.Precipitation = ParseEnum(el.GetAttribute("Precipitation"), PrecipitationUnit.Millimeter);
            if (!string.IsNullOrEmpty(loc.Name)) cfg.Locations.Add(loc);
          }
        }

        nodes = root.SelectNodes("Images/Image");
        if (nodes != null)
        {
          foreach (XmlNode n in nodes)
          {
            var el = n as XmlElement;
            if (el == null) continue;
            var slot = new WeatherImageSlot();
            slot.Url = el.GetAttribute("Url");
            slot.Description = el.GetAttribute("Description");
            if (!string.IsNullOrEmpty(slot.Url) && cfg.Images.Count < 11) cfg.Images.Add(slot);
          }
        }

        nodes = root.SelectNodes("Feeds/Feed");
        if (nodes != null)
        {
          foreach (XmlNode n in nodes)
          {
            var el = n as XmlElement;
            if (el == null) continue;
            string url = el.GetAttribute("Url");
            if (!string.IsNullOrEmpty(url) && cfg.Feeds.Count < 3) cfg.Feeds.Add(url);
          }
        }

        nodes = root.SelectNodes("Events/Event");
        if (nodes != null)
        {
          foreach (XmlNode n in nodes)
          {
            var el = n as XmlElement;
            if (el == null) continue;
            var ev = new WeatherEvent();
            ev.Date = el.GetAttribute("Date");
            ev.Description = el.GetAttribute("Description");
            if (!string.IsNullOrEmpty(ev.Date) && cfg.Events.Count < 5) cfg.Events.Add(ev);
          }
        }
      }
      catch (Exception ex)
      {
        MediaPortal.GUI.Library.Log.Error("WorldWeather: cannot read {0}: {1}", FileName, ex.Message);
      }
      return cfg;
    }

    public void Save()
    {
      try
      {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        var doc = new XmlDocument();
        XmlElement root = doc.CreateElement("WorldWeather");
        doc.AppendChild(root);
        root.SetAttribute("Enabled", Enabled ? "true" : "false");
        root.SetAttribute("RefreshMinutes", RefreshMinutes.ToString(CultureInfo.InvariantCulture));
        root.SetAttribute("ActiveLocation", ActiveLocation.ToString(CultureInfo.InvariantCulture));
        root.SetAttribute("IconCollection", string.IsNullOrEmpty(IconCollection) ? "Default" : IconCollection);
        root.SetAttribute("PictureOfDayUrl", PictureOfDayUrl ?? "");
        root.SetAttribute("SatelliteUrl", SatelliteUrl ?? "");
        root.SetAttribute("StarrySkyUrl", StarrySkyUrl ?? "");
        root.SetAttribute("StarrySkyDescription", StarrySkyDescription ?? "");
        root.SetAttribute("ChartTheme", string.IsNullOrEmpty(ChartTheme) ? "dark" : ChartTheme);
        root.SetAttribute("Language", string.IsNullOrEmpty(Language) ? "auto" : Language);
        root.SetAttribute("Provider", string.IsNullOrEmpty(Provider) ? "Open-Meteo" : Provider);
        root.SetAttribute("OpenWeatherApiKey", OpenWeatherApiKey ?? "");
        XmlElement locs = doc.CreateElement("Locations");
        root.AppendChild(locs);
        foreach (WeatherLocation loc in Locations)
        {
          XmlElement el = doc.CreateElement("Location");
          el.SetAttribute("Name", loc.Name ?? "");
          el.SetAttribute("Latitude", loc.Latitude.ToString("0.######", CultureInfo.InvariantCulture));
          el.SetAttribute("Longitude", loc.Longitude.ToString("0.######", CultureInfo.InvariantCulture));
          el.SetAttribute("TimeZone", string.IsNullOrEmpty(loc.TimeZone) ? "auto" : loc.TimeZone);
          el.SetAttribute("Country", loc.Country ?? "");
          el.SetAttribute("Wind", loc.Wind.ToString());
          el.SetAttribute("Pressure", loc.Pressure.ToString());
          el.SetAttribute("Precipitation", loc.Precipitation.ToString());
          locs.AppendChild(el);
        }
        XmlElement imgs = doc.CreateElement("Images");
        root.AppendChild(imgs);
        foreach (WeatherImageSlot slot in Images)
        {
          if (string.IsNullOrEmpty(slot.Url)) continue;
          XmlElement el = doc.CreateElement("Image");
          el.SetAttribute("Url", slot.Url);
          el.SetAttribute("Description", slot.Description ?? "");
          imgs.AppendChild(el);
        }
        XmlElement feeds = doc.CreateElement("Feeds");
        root.AppendChild(feeds);
        foreach (string u in Feeds)
        {
          if (string.IsNullOrEmpty(u)) continue;
          XmlElement el = doc.CreateElement("Feed");
          el.SetAttribute("Url", u);
          feeds.AppendChild(el);
        }
        XmlElement events = doc.CreateElement("Events");
        root.AppendChild(events);
        foreach (WeatherEvent ev in Events)
        {
          if (string.IsNullOrEmpty(ev.Date)) continue;
          XmlElement el = doc.CreateElement("Event");
          el.SetAttribute("Date", ev.Date);
          el.SetAttribute("Description", ev.Description ?? "");
          events.AppendChild(el);
        }
        doc.Save(FileName);
      }
      catch (Exception ex)
      {
        MediaPortal.GUI.Library.Log.Error("WorldWeather: cannot write {0}: {1}", FileName, ex.Message);
      }
    }

    private static T ParseEnum<T>(string text, T fallback)
    {
      try
      {
        if (!string.IsNullOrEmpty(text)) return (T)Enum.Parse(typeof(T), text, true);
      }
      catch (Exception) { }
      return fallback;
    }

    private static bool ReadBool(XmlElement root, string name, bool def)
    {
      string v = root.GetAttribute(name);
      bool b;
      if (!string.IsNullOrEmpty(v) && bool.TryParse(v, out b)) return b;
      return def;
    }

    private static int ReadInt(XmlElement root, string name, int def, int min, int max)
    {
      int v;
      if (int.TryParse(root.GetAttribute(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
        return Math.Min(max, Math.Max(min, v));
      return def;
    }

    private static string ReadString(XmlElement root, string name, string def)
    {
      string v = root.GetAttribute(name);
      return string.IsNullOrEmpty(v) ? def : v;
    }
  }
}
