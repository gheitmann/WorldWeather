# World Weather (SharpDX) 1.3.1.999 – Stunden-Trendicons (Worksheet)

- Anlass: catavolt fragte, ob die vorhandenen WorldWeather*.xml der Skins mit der neuen Version laufen.
  Bestandsaufnahme: 7 Skins haben 348-465 Tokens; einzig die Familien ForecastHourNTemperatureImage,
  -PressureImage, -HumidityImage und -PrecipitationImage (12 Varianten, 48 Tokens) wurden nicht gesetzt.
- `src/WeatherTags.cs`: `TrendName(cur, prev)` (up/down/constant, leer bei NaN) und `TrendImage(...)`
  loest `Media\WorldWeather\Condition\up.png|down.png|constant.png` in der Haut auf (leer, wenn nicht vorhanden).
  Stunden 0..15: Vergleich mit der Vorstunde, Stunde 0 mit den aktuellen Werten (Now). Leere Slots setzen die
  4 Properties auf "".
- Version 1.3.1.999 in AssemblyInfo, build_template.py, indexed.xml, package.py, README.
- Build: MSBuild 18 BuildTools, `/p:FrameworkPathOverride=.../Temp/opencode/net472ref`, 0 Fehler,
  DLL 93.696 B, SHA-256 ef52468c99fa2e2aa2a1cc324f3cd5d9be1606d70127ba3952790a245d2f9aec.
- Offline-Test: csc-Probe `TestTrend.cs` gegen die gebaute DLL, 7 Faelle, 0 Fehler.
- Client-Test x64 (Ares): file version 1.3.1.999, Init window 7977 skin loaded=True,
  published Berlin (Open-Meteo), keine WorldWeather-Fehlerzeilen.
- Paket: WorldWeather-1.3.1.999-MP139.mpe1, 40.353 B, SHA-256 d090e87c7d2cfb2dac912ed0663f53a2d0802692e7db565bb6aab6f8da2a1808.
