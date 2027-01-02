using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace WorldWeather
{
  /// <summary>Konfigurationsdialog (MediaPortal Configuration > Plugins > World Weather).</summary>
  public class SetupForm : Form
  {
    private WeatherConfig _cfg;
    private readonly TextBox _name;
    private readonly TextBox _lat;
    private readonly TextBox _lon;
    private readonly TextBox _tz;
    private readonly NumericUpDown _refresh;
    private readonly CheckBox _enabled;
    private readonly ComboBox _wind;
    private readonly ComboBox _pressure;
    private readonly ComboBox _chartTheme;
    private readonly ComboBox _language;
    private readonly ComboBox _provider;
    private readonly TextBox _apiKey;
    private readonly Label _status;
    private readonly TextBox _feeds;
    private readonly TextBox _images;
    private readonly TextBox _events;
    private readonly TextBox _pictureUrl;
    private readonly TextBox _satelliteUrl;
    private readonly TextBox _starryUrl;
    private readonly TextBox _starryDesc;

    public SetupForm()
    {
      _cfg = WeatherConfig.Load();
      Text = "World Weather (Open-Meteo)";
      Width = 620;
      Height = 580;
      StartPosition = FormStartPosition.CenterParent;
      FormBorderStyle = FormBorderStyle.FixedDialog;
      MaximizeBox = false;

      var tabs = new TabControl();
      tabs.Left = 8; tabs.Top = 8; tabs.Width = 590; tabs.Height = 462;
      Controls.Add(tabs);

      var tabWeather = new TabPage("Weather");
      tabs.TabPages.Add(tabWeather);
      var tabImages = new TabPage("Images & feeds");
      tabs.TabPages.Add(tabImages);
      var tabCalendar = new TabPage("Calendar & extras");
      tabs.TabPages.Add(tabCalendar);

      // --- Tab Weather ---
      var lbl = new Label();
      lbl.Text = "Weather plugin for MediaPortal 1.39. Data source: Open-Meteo (free, no API key).\r\nCoordinates are WGS84 decimal degrees (e.g. Berlin: 52.52, 13.41).";
      lbl.Left = 12; lbl.Top = 12; lbl.Width = 550; lbl.Height = 44;
      tabWeather.Controls.Add(lbl);

      _enabled = new CheckBox();
      _enabled.Text = "Enable weather updates";
      _enabled.Left = 12; _enabled.Top = 62; _enabled.Width = 240;
      _enabled.Checked = _cfg.Enabled;
      tabWeather.Controls.Add(_enabled);

      int y = 96;
      _name = AddRow(tabWeather, "Location name:", ref y);
      _lat = AddRow(tabWeather, "Latitude:", ref y);
      _lon = AddRow(tabWeather, "Longitude:", ref y);
      _tz = AddRow(tabWeather, "Time zone (e.g. Europe/Berlin or auto):", ref y);

      AddComboRow(tabWeather, "Wind unit:", ref y, new[] { "Kmh", "Ms", "Mph", "Kts" }, out _wind);
      AddComboRow(tabWeather, "Pressure unit:", ref y, new[] { "Hpa", "Mmhg" }, out _pressure);
      AddComboRow(tabWeather, "Chart theme:", ref y, new[] { "dark", "light" }, out _chartTheme);
      AddComboRow(tabWeather, "Language (auto/en/de):", ref y, new[] { "auto", "en", "de" }, out _language);
      AddComboRow(tabWeather, "Weather provider:", ref y, new[] { "Open-Meteo", "OpenWeatherMap" }, out _provider);
      _apiKey = AddRow(tabWeather, "OpenWeatherMap API key:", ref y);

      var lblRef = new Label();
      lblRef.Text = "Refresh interval (minutes):"; lblRef.Left = 12; lblRef.Top = y + 4; lblRef.Width = 160; tabWeather.Controls.Add(lblRef);
      _refresh = new NumericUpDown();
      _refresh.Left = 180; _refresh.Top = y; _refresh.Width = 70; _refresh.Minimum = 1; _refresh.Maximum = 1440;
      _refresh.Value = Math.Min(1440, Math.Max(1, _cfg.RefreshMinutes));
      tabWeather.Controls.Add(_refresh);

      // --- Tab Images & feeds ---
      var l1 = new Label();
      l1.Text = "Weather images (up to 11), one per line: URL | Description";
      l1.Left = 12; l1.Top = 12; l1.Width = 550; tabImages.Controls.Add(l1);
      _images = new TextBox();
      _images.Multiline = true; _images.ScrollBars = ScrollBars.Vertical;
      _images.Left = 12; _images.Top = 34; _images.Width = 560; _images.Height = 150;
      tabImages.Controls.Add(_images);

      var l2 = new Label();
      l2.Text = "RSS / Atom feed URLs (up to 3), one per line:";
      l2.Left = 12; l2.Top = 196; l2.Width = 550; tabImages.Controls.Add(l2);
      _feeds = new TextBox();
      _feeds.Multiline = true; _feeds.ScrollBars = ScrollBars.Vertical;
      _feeds.Left = 12; _feeds.Top = 218; _feeds.Width = 560; _feeds.Height = 70;
      tabImages.Controls.Add(_feeds);

      _pictureUrl = AddRow(tabImages, "Picture of the day URL:", ref y);
      y = 296;
      _pictureUrl.Left = 180; _pictureUrl.Top = 292;
      _satelliteUrl = AddRow(tabImages, "Satellite image URL:", ref y);
      _starryUrl = AddRow(tabImages, "Starry sky image URL:", ref y);
      _starryDesc = AddRow(tabImages, "Starry sky description:", ref y);

      // --- Tab Calendar & extras ---
      var l3 = new Label();
      l3.Text = "Own calendar entries (up to 5), one per line: dd.MM. | Description\r\n(e.g. 03.04. | Birthday)";
      l3.Left = 12; l3.Top = 12; l3.Width = 550; l3.Height = 34; tabCalendar.Controls.Add(l3);
      _events = new TextBox();
      _events.Multiline = true; _events.ScrollBars = ScrollBars.Vertical;
      _events.Left = 12; _events.Top = 52; _events.Width = 560; _events.Height = 150;
      tabCalendar.Controls.Add(_events);

      var l4 = new Label();
      l4.Text = "History uses the Open-Meteo archive API (same day of the last 5 years).\r\nCharts and downloaded images are stored in <Thumbs>\\WorldWeather.";
      l4.Left = 12; l4.Top = 216; l4.Width = 550; l4.Height = 44; tabCalendar.Controls.Add(l4);

      // Buttons and status line sit below the tab control: they used to be placed
      // inside the tab control's bounds and were hidden behind it.
      var save = new Button();
      save.Text = "Save";
      save.Left = 376; save.Top = 478; save.Width = 100;
      save.Click += delegate { SaveCfg(); };
      Controls.Add(save);
      save.BringToFront();

      var close = new Button();
      close.Text = "Close";
      close.Left = 486; close.Top = 478; close.Width = 100;
      close.Click += delegate { Close(); };
      Controls.Add(close);
      close.BringToFront();

      _status = new Label();
      _status.Left = 12; _status.Top = 476; _status.Width = 350; _status.Height = 44;
      _status.ForeColor = Color.Gray;
      _status.Text = "Configuration file: " + WeatherConfig.FileName;
      Controls.Add(_status);
      _status.BringToFront();

      LoadLocation();
      LoadExtras();
    }

    private TextBox AddRow(Control parent, string label, ref int y)
    {
      var l = new Label();
      l.Text = label; l.Left = 12; l.Top = y + 4; l.Width = 160;
      parent.Controls.Add(l);
      var t = new TextBox();
      t.Left = 180; t.Top = y; t.Width = 390;
      parent.Controls.Add(t);
      y += 30;
      return t;
    }

    private void AddComboRow(Control parent, string label, ref int y, string[] items, out ComboBox combo)
    {
      var l = new Label();
      l.Text = label; l.Left = 12; l.Top = y + 4; l.Width = 160; parent.Controls.Add(l);
      combo = new ComboBox();
      combo.Left = 180; combo.Top = y; combo.Width = 120; combo.DropDownStyle = ComboBoxStyle.DropDownList;
      combo.Items.AddRange(items);
      parent.Controls.Add(combo);
      y += 32;
    }

    private void LoadLocation()
    {
      WeatherLocation loc = _cfg.Active;
      if (loc != null)
      {
        _name.Text = loc.Name;
        _lat.Text = loc.Latitude.ToString("0.######", CultureInfo.InvariantCulture);
        _lon.Text = loc.Longitude.ToString("0.######", CultureInfo.InvariantCulture);
        _tz.Text = loc.TimeZone;
        _wind.SelectedItem = loc.Wind.ToString();
        _pressure.SelectedItem = loc.Pressure.ToString();
      }
      if (_wind.SelectedIndex < 0) _wind.SelectedIndex = 0;
      if (_pressure.SelectedIndex < 0) _pressure.SelectedIndex = 0;
      _chartTheme.SelectedItem = _cfg.ChartTheme;
      if (_chartTheme.SelectedIndex < 0) _chartTheme.SelectedIndex = 0;
      _language.SelectedItem = _cfg.Language;
      if (_language.SelectedIndex < 0) _language.SelectedIndex = 0;
      _provider.SelectedItem = string.IsNullOrEmpty(_cfg.Provider) ? "Open-Meteo" : _cfg.Provider;
      if (_provider.SelectedIndex < 0) _provider.SelectedIndex = 0;
      _apiKey.Text = _cfg.OpenWeatherApiKey ?? "";
    }

    private void LoadExtras()
    {
      var img = new List<string>();
      foreach (WeatherImageSlot s in _cfg.Images) img.Add(s.Url + " | " + (s.Description ?? ""));
      _images.Text = string.Join("\r\n", img.ToArray());
      _feeds.Text = string.Join("\r\n", _cfg.Feeds.ToArray());
      var ev = new List<string>();
      foreach (WeatherEvent e in _cfg.Events) ev.Add(e.Date + " | " + (e.Description ?? ""));
      _events.Text = string.Join("\r\n", ev.ToArray());
      _pictureUrl.Text = _cfg.PictureOfDayUrl ?? "";
      _satelliteUrl.Text = _cfg.SatelliteUrl ?? "";
      _starryUrl.Text = _cfg.StarrySkyUrl ?? "";
      _starryDesc.Text = _cfg.StarrySkyDescription ?? "";
    }

    private static string[] SplitLines(string text)
    {
      var list = new List<string>();
      foreach (string raw in (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
      {
        string s = raw.Trim();
        if (s.Length > 0) list.Add(s);
      }
      return list.ToArray();
    }

    private void SaveCfg()
    {
      double lat, lon;
      if (string.IsNullOrWhiteSpace(_name.Text) ||
          !double.TryParse(_lat.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out lat) ||
          !double.TryParse(_lon.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out lon))
      {
        MessageBox.Show("Please enter a location name and valid latitude/longitude values (decimal degrees).");
        return;
      }
      if (lat < -90 || lat > 90 || lon < -180 || lon > 180)
      {
        MessageBox.Show("Latitude must be between -90 and 90, longitude between -180 and 180 (e.g. Berlin: 52.52, 13.41).");
        return;
      }
      string tz = string.IsNullOrWhiteSpace(_tz.Text) ? "auto" : _tz.Text.Trim();
      if (!WeatherConfig.IsValidTimeZone(tz))
      {
        MessageBox.Show("Time zone \"" + tz + "\" is not valid. Use \"auto\" or an IANA zone name such as \"Europe/Berlin\" (no comma, no spaces).");
        return;
      }
      var loc = new WeatherLocation();
      loc.Name = _name.Text.Trim();
      loc.Latitude = lat;
      loc.Longitude = lon;
      loc.TimeZone = tz;
      loc.Wind = (WindUnit)Enum.Parse(typeof(WindUnit), _wind.SelectedItem.ToString(), true);
      loc.Pressure = (PressureUnit)Enum.Parse(typeof(PressureUnit), _pressure.SelectedItem.ToString(), true);
      if (_cfg.Active != null) loc.Country = _cfg.Active.Country;
      _cfg.Locations.Clear();
      _cfg.Locations.Add(loc);
      _cfg.ActiveLocation = 0;
      _cfg.Enabled = _enabled.Checked;
      _cfg.RefreshMinutes = (int)_refresh.Value;
      _cfg.ChartTheme = _chartTheme.SelectedItem.ToString();
      _cfg.Language = _language.SelectedItem.ToString();
      _cfg.Provider = _provider.SelectedItem.ToString();
      _cfg.OpenWeatherApiKey = _apiKey.Text.Trim();

      _cfg.Images.Clear();
      foreach (string line in SplitLines(_images.Text))
      {
        if (_cfg.Images.Count >= 11) break;
        string[] parts = line.Split(new[] { '|' }, 2);
        string url = parts[0].Trim();
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
        var slot = new WeatherImageSlot();
        slot.Url = url;
        slot.Description = parts.Length > 1 ? parts[1].Trim() : "";
        _cfg.Images.Add(slot);
      }
      _cfg.Feeds.Clear();
      foreach (string line in SplitLines(_feeds.Text))
      {
        if (_cfg.Feeds.Count >= 3) break;
        if (line.StartsWith("http", StringComparison.OrdinalIgnoreCase)) _cfg.Feeds.Add(line);
      }
      _cfg.Events.Clear();
      foreach (string line in SplitLines(_events.Text))
      {
        if (_cfg.Events.Count >= 5) break;
        string[] parts = line.Split(new[] { '|' }, 2);
        var ev = new WeatherEvent();
        ev.Date = parts[0].Trim();
        ev.Description = parts.Length > 1 ? parts[1].Trim() : "";
        _cfg.Events.Add(ev);
      }
      _cfg.PictureOfDayUrl = _pictureUrl.Text.Trim();
      _cfg.SatelliteUrl = _satelliteUrl.Text.Trim();
      _cfg.StarrySkyUrl = _starryUrl.Text.Trim();
      _cfg.StarrySkyDescription = _starryDesc.Text.Trim();
      _cfg.Save();
      _status.Text = "Saved to " + WeatherConfig.FileName;
    }
  }
}
