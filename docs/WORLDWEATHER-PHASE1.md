# World Weather (SharpDX) – Phase 1 (Kern), Worksheet

- Neubau C# (net472, AnyCPU), Quellen: `src/WorldWeatherPlugin.cs` (GUIWindow ID 7977 + ISetupForm,
  Timer 30 s, lädt `WorldWeather.xml` der Skin, Refresh beim Init/Seitenaufruf/Intervall),
  `src/OpenMeteo.cs` (HttpClient + Newtonsoft.Json, current/daily/hourly),
  `src/WeatherTags.cs` (WMO→Text/Icon, Einheiten, 16 Kompassrichtungen, Pfad-Auflösung für Icons/Windpfeile),
  `src/WeatherConfig.cs`, `src/SetupForm.cs`.
- Phase 0: `docs/WORLDWEATHER-TAGS.md` (606 eindeutige `#WorldWeather.*`-Tokens aus 9+ Skins, 248 Familien) + `docs/skin-tags.txt`.
- Testläufe (runtime-test-x64/-x86, Skin Ares):
  - Laden: `Init (window 7977, skin loaded=True, locations=1, enabled=True, active=0)`
  - Open-Meteo live: `published Berlin: 7°C, Moderate drizzle, wind 8 km/h, pressure 1021 hPa, humidity 97%, icon 9; hours=16 days=7`
  - BasicHome-Screenshot zeigt 7°C + Regen-Icon (Icon 9 aus `Media\Weather\128x128\`)
- Fehlerbehebung: JSON-Zahlen wurden zunächst kultursensitiv geparst (`JToken.ToString()` → „2,09") → `Convert.ToDouble/Int32` mit InvariantCulture.
- Paket: `tools/build_template.py` (NS `6b1c9e4d-2a7f-4d3e-9f5a-8c0b1d2e3f4a`, Version 1.0.0.999),
  MpeIndex `installable=1`, `tools/package.py` → 1 Datei, 16.586 B, SHA-256 `51d75a2dee3b5c662bfd7c1271510086a5644a3a3599249669d04f3375865834`.
