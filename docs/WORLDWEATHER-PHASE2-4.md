# World Weather (SharpDX) 1.1.0.999 – Abschluss Phase 2–4 (Worksheet)

- Quellen neu: `src/Astronomy.cs` (Sonnen-/Mondposition NOAA/Meeus-Kurzterme, Mondphasen, Tierkreis, Ostern,
  Feiertage/Saisons), `src/Charts.cs` (PNG-Liniendiagramme via GDI+, transparent), `src/WeatherExtras.cs`
  (Uebersetzungen, Ortsdaten, Astronomie-Properties, Kalender, Bilder-Download+Cache, RSS/Atom-Feeds,
  Historie ueber archive-api.open-meteo.com mit Tages-Cache, Chart-Properties).
- Erweitert: `WeatherConfig` (Images/Feeds/Events/PictureOfDay/Satellite/StarrySky), `OpenMeteo`
  (hourly visibility, daily daylight_duration/sunshine_duration, utc_offset_seconds), `WeatherTags`
  (UVIndex, Visibility, IconDescription, Wind, ForecastDayCount, Provider-Felder), `WorldWeatherPlugin`
  (OnAction: links/rechts = View, hoch/runter = ConditionView; Extras-Logzeile; View wird nicht mehr
  beim Refresh zurueckgesetzt), `SetupForm` (Tabs Weather / Images & feeds / Calendar & extras).
- HTTP-Redirects: HttpClient (net472) folgt 308 nicht -> eigener Redirect-Folger fuer Feeds und Bilder
  (Tagesschau-Feed lieferte 308 Permanent Redirect).
- Tests (Ares, runtime-test-x64 und -x86, DLL 75.264 B):
  - `published Berlin: 7°C, Slight rain, wind 8 km/h, pressure 1021 hPa, humidity 97%, icon 11; hours=16 days=7`
  - `extras: week=51 zodiac=Sagittarius moon=Waxing crescent sunrise=08:10 sunset=15:52 dewpoint=7°C uv=0
    visibility=6.7 km dayChart=True hourChart=True historyYears=5 historyChart=True
    feed0=tagesschau.de - Die Nachrichten der ARD feed0text="Hidden Champions" an der Börse ... img0=true`
  - Dateien in `data\thumbs\WorldWeather`: chart-day.png, chart-hour.png, chart-history.png, history.json,
    ImageWeather0.jpg, PictureOfDay.jpg, Satellite.jpg, StarrySky.jpg
- Paket: `tools/build_template.py` auf 1.1.0.999 umgestellt, MpeIndex `installable=1`, `package.py` ->
  WorldWeather-1.1.0.999-MP139.mpe1, 33.500 B, SHA-256 ac92c9fd4cf98fa91caefdf755a63fa23c654de04134eed883cfae62b54c7e3e.
