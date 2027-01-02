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
  [PluginIcons("WorldWeather.PluginIcon.png", "WorldWeather.PluginIconDisabled.png")]
  public class WorldWeatherPlugin : GUIWindow, ISetupForm
  {
    private const int WindowId = 7977;
    private System.Threading.Timer _timer;
    private int _busy;
    private WeatherConfig _cfg = new WeatherConfig();
    private int _viewIndex;
    private int _conditionViewIndex;
    private static readonly string[] Views = { "Condition", "Image", "Astronomy", "Calendar", "History" };
    private static readonly string[] ConditionViews = { "Normal", "Graphic", "Hour", "History" };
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
      GUIPropertyManager.SetProperty("#WorldWeather.View", Views[_viewIndex]);
      GUIPropertyManager.SetProperty("#WorldWeather.ConditionView", ConditionViews[_conditionViewIndex]);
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
      GUIPropertyManager.SetProperty("#WorldWeather.View", Views[_viewIndex]);
      GUIPropertyManager.SetProperty("#WorldWeather.ConditionView", ConditionViews[_conditionViewIndex]);
    }

    public override void OnAction(MediaPortal.GUI.Library.Action action)
    {
      if (action != null)
      {
        switch (action.wID)
        {
          case MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_LEFT:
            _viewIndex = (_viewIndex + Views.Length - 1) % Views.Length;
            GUIPropertyManager.SetProperty("#WorldWeather.View", Views[_viewIndex]);
            Log.Info("WorldWeather: view -> {0}", Views[_viewIndex]);
            return;
          case MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_RIGHT:
            _viewIndex = (_viewIndex + 1) % Views.Length;
            GUIPropertyManager.SetProperty("#WorldWeather.View", Views[_viewIndex]);
            Log.Info("WorldWeather: view -> {0}", Views[_viewIndex]);
            return;
          case MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_UP:
            _conditionViewIndex = (_conditionViewIndex + ConditionViews.Length - 1) % ConditionViews.Length;
            GUIPropertyManager.SetProperty("#WorldWeather.ConditionView", ConditionViews[_conditionViewIndex]);
            Log.Info("WorldWeather: condition view -> {0}", ConditionViews[_conditionViewIndex]);
            return;
          case MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_DOWN:
            _conditionViewIndex = (_conditionViewIndex + 1) % ConditionViews.Length;
            GUIPropertyManager.SetProperty("#WorldWeather.ConditionView", ConditionViews[_conditionViewIndex]);
            Log.Info("WorldWeather: condition view -> {0}", ConditionViews[_conditionViewIndex]);
            return;
        }
      }
      base.OnAction(action);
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

    private static string Get(string tag)
    {
      try { return GUIPropertyManager.GetProperty("#WorldWeather." + tag) ?? ""; }
      catch (Exception) { return ""; }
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
      Lang.Init(_cfg.Language);
      Charts.Theme = _cfg.ChartTheme;
      WeatherLocation loc = _cfg.Active;
      if (loc == null)
      {
        Log.Info("WorldWeather: no location configured (create {0})", WeatherConfig.FileName);
        return;
      }
      try
      {
        if (!WeatherConfig.IsValidTimeZone(loc.TimeZone))
          Log.Warn("WorldWeather: invalid time zone '{0}', using auto", loc.TimeZone);
        Log.Info("WorldWeather: fetching weather for {0} ({1}, {2}) from {3}", loc.Name, loc.Latitude, loc.Longitude, _cfg.Provider);
        WeatherSnapshot snap = WeatherProvider.Fetch(_cfg, loc);
        WeatherTags.Publish(snap, loc, _cfg);
        WeatherExtras.Publish(snap, loc, _cfg);
        Log.Info("WorldWeather: extras: week={0} zodiac={1} moon={2} sunrise={3} sunset={4} dewpoint={5} uv={6} visibility={7} dayChart={8} hourChart={9} historyYears={10} historyChart={11} feed0={12} feed0text={13} img0={14} geoClock={15} calendarSpring={16}",
                 Get("CalendarWeek"), Get("TodayZodiac"), Get("LocationMoonPhase"), Get("LocationSunriseTime"), Get("LocationSunsetTime"),
                 Get("TodayDewPoint"), Get("TodayUVIndex"), Get("TodayVisibility"),
                 !string.IsNullOrEmpty(Get("ForecastDayTemperatureChart")), !string.IsNullOrEmpty(Get("ForecastHourTemperatureChart")),
                 Get("HistoryYearCount"), !string.IsNullOrEmpty(Get("HistoryYearTemperatureChart")),
                 Get("Feed0Description"), Get("Feed0Text").Length > 40 ? Get("Feed0Text").Substring(0, 40) + "..." : Get("Feed0Text"),
                 Get("ImageWeather0Enabled"), Get("ImageGeoClock"), Get("CalendarSpringSeason"));
        Log.Info("WorldWeather: limits: lang={0} theme={1} transTemp={2} day0={3} cond0={4} histMinP={5} histMaxP={6} histMeanP={7} histMinWind={8} humChart={9} presChart={10} providerIcon={11}",
                 Lang.Language, _cfg.ChartTheme, Get("TranslationTemperature"), Get("ForecastDay0Day"), Get("ForecastDay0Condition"),
                 Get("HistoryYear0MinPressure"), Get("HistoryYear0MaxPressure"), Get("HistoryYear0MinMaxPressure"), Get("HistoryYear0MinWindSpeed"),
                 !string.IsNullOrEmpty(Get("HistoryYearHumidityChart")), !string.IsNullOrEmpty(Get("HistoryYearPressureChart")),
                 !string.IsNullOrEmpty(Get("ProviderImage")));
        WeatherNow now = snap.Now;
        Log.Info("WorldWeather: published {0} ({9}): {1}, {2}, wind {3}, pressure {4}, humidity {5}, icon {6}; hours={7} days={8}",
                 loc.Name,
                 now != null ? WeatherTags.Temp(loc, now.Temperature) : "",
                 now != null ? Wmo.Condition(now.WeatherCode) : "",
                 now != null ? WeatherTags.Wind(loc, now.WindSpeed) : "",
                 now != null ? WeatherTags.Pressure(loc, now.Pressure) : "",
                 now != null && now.Humidity >= 0 ? now.Humidity + "%" : "",
                 now != null ? Wmo.Icon(now.WeatherCode, now.IsDay).ToString(CultureInfo.InvariantCulture) : "",
                 snap.Hours.Count, snap.Days.Count, _cfg.Provider);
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
