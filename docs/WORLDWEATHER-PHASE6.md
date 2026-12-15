# World Weather (SharpDX) 1.3.0.999 – optionaler Zweitprovider OpenWeatherMap (Worksheet)

- `src/OpenWeather.cs`: OWM API 2.5 (/weather + /forecast, units=metric, lang=en), `OpenWeather.ToWmo(id)`
  (200-232→95/96, 3xx→51/53/55, 5xx→61/63/65/66/80/81, 6xx→71/73/75/66/85/86, 7xx→45/48/99, 80x→0/1/2/3),
  Dewpoint (Magnus) aus temp/humidity, Tag/Nacht aus Icon-Suffix, 16 Stunden-Slots aus 3-h-Eintraegen,
  Tage nach lokalem Datum gruppiert (heute mit aktuellen Werten+rise/set, weitere ohne rise/set/UV).
- `WeatherProvider.Fetch(cfg, loc)` waehlt Provider; `WeatherConfig.Provider` (Default "Open-Meteo") und
  `OpenWeatherApiKey`; SetupForm: Combo "Weather provider", Feld "OpenWeatherMap API key" (Dialog 610px hoch).
- Plugin-Log: `fetching weather ... from <Provider>` und `published <Ort> (<Provider>): ...`.
- Offline-Parser-Test `mp-tools/wwtest/{TestOw.cs,build.py}` (csc, Newtonsoft.Json/Utils/Common.Utils/Core aus
  runtime-test-x64): Ergebnis siehe README 1.3.0.999.
- Client-Tests (Ares): x64 Open-Meteo OK; x86 OWM leerer Key -> Exception geloggt; x86 OWM Dummy-Key ->
  HTTP 401 geloggt; x86 Open-Meteo (de/light) OK.
- Paket: WorldWeather-1.3.0.999-MP139.mpe1, 40.128 B, SHA-256 4721d42e49121146de29f2b056dfa5a3822bd36f21a31b2ec460177d383d125b.
