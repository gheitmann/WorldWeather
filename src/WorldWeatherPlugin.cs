using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using MediaPortal.Configuration;
using MediaPortal.GUI.Library;

namespace WorldWeather
{
  /// <summary>
  /// World Weather (SharpDX) - clean-room successor of "World Weather" (Micropolis) for MediaPortal 1.39.
  /// Phase 1: Open-Meteo provider, current conditions / 7-day forecast / 16-hour hourly forecast,
  /// publishing the #WorldWeather.* skin properties; window ID 7977 (skin files WorldWeather*.xml).
  /// </summary>
  public class WorldWeatherPlugin : GUIWindow, ISetupForm
  {
    private const int WindowId = 7977;
    private System.Threading.Timer _timer;
    private int _busy;
    private WeatherConfig _cfg = new WeatherConfig();
    private DateTime _nextRefresh = DateTime.MinValue;

    public override int GetID
    {
      get { return WindowId; }
    }

    public override bool Init()
    {
      bool ok = Load(GUIGraphicsContext.Skin + @"\WorldWeather.xml");
      _cfg = WeatherConfig.Load();
      Log.Info("WorldWeather: Init (window 7977, skin loaded={0}, locations={1}, enabled={2}, active={3})",
               ok, _cfg.Locations.Count, _cfg.Enabled, _cfg.ActiveLocation);
      _nextRefresh = DateTime.MinValue;
      _timer = new System.Threading.Timer(Tick, null, 2000, 30000);
      return ok;
    }

    public override void DeInit()
    {
      if (_timer != null) { try { _timer.Dispose(); } catch (Exception) { } _timer = null; }
      Log.Info("WorldWeather: DeInit");
      base.DeInit();
    }

    protected override void OnPageLoad()
    {
      base.OnPageLoad();
      _nextRefresh = DateTime.MinValue;
    }

    private void Tick(object state)
    {
      if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0) return;
      try
      {
        if (DateTime.Now >= _nextRefresh) Refresh();
      }
      catch (Exception ex) { Log.Error("WorldWeather: Tick error: {0}", ex.Message); }
      finally { Interlocked.Exchange(ref _busy, 0); }
    }

    private void Refresh()
    {
      _cfg = WeatherConfig.Load();
      int mins = Math.Max(1, _cfg.RefreshMinutes);
      _nextRefresh = DateTime.Now.AddMinutes(mins);
      if (!_cfg.Enabled)
      {
        Log.Info("WorldWeather: disabled in configuration");
        return;
      }
      WeatherLocation loc = _cfg.Active;
      if (loc == null)
      {
        Log.Info("WorldWeather: no location configured (create {0})", WeatherConfig.FileName);
        return;
      }
      try
      {
        Log.Info("WorldWeather: fetching weather for {0} ({1}, {2}) from Open-Meteo", loc.Name, loc.Latitude, loc.Longitude);
        WeatherSnapshot snap = OpenMeteo.Fetch(loc);
        WeatherTags.Publish(snap, loc, _cfg);
        WeatherNow now = snap.Now;
        Log.Info("WorldWeather: published {0}: {1}, {2}, wind {3}, pressure {4}, humidity {5}, icon {6}; hours={7} days={8}",
                 loc.Name,
                 now != null ? WeatherTags.Temp(loc, now.Temperature) : "",
                 now != null ? Wmo.Condition(now.WeatherCode) : "",
                 now != null ? WeatherTags.Wind(loc, now.WindSpeed) : "",
                 now != null ? WeatherTags.Pressure(loc, now.Pressure) : "",
                 now != null && now.Humidity >= 0 ? now.Humidity + "%" : "",
                 now != null ? Wmo.Icon(now.WeatherCode, now.IsDay).ToString(CultureInfo.InvariantCulture) : "",
                 snap.Hours.Count, snap.Days.Count);
        if (snap.Days.Count > 0)
        {
          DayItem d = snap.Days[0];
          Log.Info("WorldWeather: today high {0}, low {1}, condition {2}; tomorrow: high {3}, low {4}, {5}",
                   WeatherTags.Temp(loc, d.TempMax), WeatherTags.Temp(loc, d.TempMin), Wmo.Condition(d.WeatherCode),
                   snap.Days.Count > 1 ? WeatherTags.Temp(loc, snap.Days[1].TempMax) : "",
                   snap.Days.Count > 1 ? WeatherTags.Temp(loc, snap.Days[1].TempMin) : "",
                   snap.Days.Count > 1 ? Wmo.Condition(snap.Days[1].WeatherCode) : "");
        }
      }
      catch (Exception ex)
      {
        Log.Error("WorldWeather: refresh failed: {0}", ex);
      }
    }

    #region ISetupForm

    public string PluginName()
    {
      return "World Weather";
    }

    public string Description()
    {
      return "Weather plugin (clean-room successor of World Weather, Open-Meteo provider). Displays current conditions, 7-day forecast and 16-hour hourly forecast using the #WorldWeather.* skin properties (window 7977).";
    }

    public string Author()
    {
      return "clean-room rebuild by gheitmann (Open-Meteo); successor of World Weather by Micropolis";
    }

    public bool DefaultEnabled()
    {
      return true;
    }

    public bool CanEnable()
    {
      return true;
    }

    public int GetWindowId()
    {
      return WindowId;
    }

    public bool HasSetup()
    {
      return true;
    }

    public void ShowPlugin()
    {
      using (var f = new SetupForm())
      {
        f.ShowDialog();
      }
    }

    public bool GetHome(out string strButtonText, out string strButtonImage, out string strButtonImageFocus, out string strPictureImage)
    {
      strButtonText = PluginName();
      strButtonImage = string.Empty;
      strButtonImageFocus = string.Empty;
      strPictureImage = string.Empty;
      return false;
    }

    #endregion
  }
}
