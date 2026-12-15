using System;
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
    private readonly Label _status;

    public SetupForm()
    {
      _cfg = WeatherConfig.Load();
      Text = "World Weather (Open-Meteo)";
      Width = 540;
      Height = 380;
      StartPosition = FormStartPosition.CenterParent;
      FormBorderStyle = FormBorderStyle.FixedDialog;
      MaximizeBox = false;

      var lbl = new Label();
      lbl.Text = "Weather plugin for MediaPortal 1.39. Data source: Open-Meteo (free, no API key).\r\nCoordinates are WGS84 decimal degrees (e.g. Berlin: 52.52, 13.41).";
      lbl.Left = 12; lbl.Top = 12; lbl.Width = 500; lbl.Height = 44;
      Controls.Add(lbl);

      _enabled = new CheckBox();
      _enabled.Text = "Enable weather updates";
      _enabled.Left = 12; _enabled.Top = 62; _enabled.Width = 240;
      _enabled.Checked = _cfg.Enabled;
      Controls.Add(_enabled);

      int y = 96;
      _name = AddRow("Location name:", ref y);
      _lat = AddRow("Latitude:", ref y);
      _lon = AddRow("Longitude:", ref y);
      _tz = AddRow("Time zone (e.g. Europe/Berlin, auto):", ref y);

      var lblWind = new Label();
      lblWind.Text = "Wind unit:"; lblWind.Left = 12; lblWind.Top = y + 4; lblWind.Width = 160; Controls.Add(lblWind);
      _wind = new ComboBox();
      _wind.Left = 180; _wind.Top = y; _wind.Width = 120; _wind.DropDownStyle = ComboBoxStyle.DropDownList;
      _wind.Items.AddRange(new object[] { "Kmh", "Ms", "Mph", "Kts" });
      Controls.Add(_wind);
      y += 32;

      var lblPr = new Label();
      lblPr.Text = "Pressure unit:"; lblPr.Left = 12; lblPr.Top = y + 4; lblPr.Width = 160; Controls.Add(lblPr);
      _pressure = new ComboBox();
      _pressure.Left = 180; _pressure.Top = y; _pressure.Width = 120; _pressure.DropDownStyle = ComboBoxStyle.DropDownList;
      _pressure.Items.AddRange(new object[] { "Hpa", "Mmhg" });
      Controls.Add(_pressure);
      y += 32;

      var lblRef = new Label();
      lblRef.Text = "Refresh interval (minutes):"; lblRef.Left = 12; lblRef.Top = y + 4; lblRef.Width = 160; Controls.Add(lblRef);
      _refresh = new NumericUpDown();
      _refresh.Left = 180; _refresh.Top = y; _refresh.Width = 70; _refresh.Minimum = 1; _refresh.Maximum = 1440;
      _refresh.Value = Math.Min(1440, Math.Max(1, _cfg.RefreshMinutes));
      Controls.Add(_refresh);
      y += 36;

      var save = new Button();
      save.Text = "Save";
      save.Left = 180; save.Top = y; save.Width = 90;
      save.Click += delegate { SaveCfg(); };
      Controls.Add(save);

      var close = new Button();
      close.Text = "Close";
      close.Left = 280; close.Top = y; close.Width = 90;
      close.Click += delegate { Close(); };
      Controls.Add(close);

      _status = new Label();
      _status.Left = 12; _status.Top = y + 36; _status.Width = 500; _status.Height = 44;
      _status.ForeColor = Color.Gray;
      _status.Text = "Configuration file: " + WeatherConfig.FileName;
      Controls.Add(_status);

      LoadLocation();
    }

    private TextBox AddRow(string label, ref int y)
    {
      var l = new Label();
      l.Text = label; l.Left = 12; l.Top = y + 4; l.Width = 160;
      Controls.Add(l);
      var t = new TextBox();
      t.Left = 180; t.Top = y; t.Width = 320;
      Controls.Add(t);
      y += 30;
      return t;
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
      var loc = new WeatherLocation();
      loc.Name = _name.Text.Trim();
      loc.Latitude = lat;
      loc.Longitude = lon;
      loc.TimeZone = string.IsNullOrWhiteSpace(_tz.Text) ? "auto" : _tz.Text.Trim();
      loc.Wind = (WindUnit)Enum.Parse(typeof(WindUnit), _wind.SelectedItem.ToString(), true);
      loc.Pressure = (PressureUnit)Enum.Parse(typeof(PressureUnit), _pressure.SelectedItem.ToString(), true);
      _cfg.Locations.Clear();
      _cfg.Locations.Add(loc);
      _cfg.ActiveLocation = 0;
      _cfg.Enabled = _enabled.Checked;
      _cfg.RefreshMinutes = (int)_refresh.Value;
      _cfg.Save();
      _status.Text = "Saved to " + WeatherConfig.FileName;
    }
  }
}
