# World Weather (SharpDX) 1.2.0.999 – Beseitigung der bekannten Grenzen (Worksheet)

- Historie: Archive-API-Abfrage erweitert um `hourly=relative_humidity_2m,pressure_msl,wind_speed_10m`
  (eine Anfrage pro Tag/Jahr). Neue JSON-Felder `humMean`, `pMean`, `pMax`, `pMin`, `wMin`; Cache-Version 2
  (`"v":2`) erzwingt Neuladen. Properties `HistoryYearNMinPressure/MaxPressure/MinMaxPressure` (MinMaxPressure =
  Stunden-Mittel) und `MinWindSpeed` werden gefuellt; neue Charts `chart-history-humidity.png` und
  `chart-history-pressure.png`.
- Chart-Theme: `ChartTheme="dark|light"` (Config + Dialog); `Charts.Theme` schaltet Grid/Achse/Text/Serienfarben um.
- Anbieter-Icon: `Charts.ProviderBadge()` erzeugt `provider_openmeteo.png` (128x36, Verlauf, "Open-Meteo") in
  `<Thumbs>\WorldWeather`; alle `*ProviderImage`-Properties zeigen darauf.
- Sprache: `src/Lang.cs` (`Language=auto|en|de`, auto liest `MediaPortal.xml` general/language); 67 deutsche
  Translation-Labels, deutsche WMO-Wettertexte, Wochentagsnamen (`de-DE`). `Lang.Init` laeuft vor dem
  Property-Publish (zuerst fehlte das -> `ForecastDay0Day` war trotz de noch "Tue").
- Tests:
  - x64 (auto -> en, dark): `limits: lang=en theme=dark transTemp=Temperature day0=Tue cond0=Slight rain
    histMinP=1017 hPa histMaxP=1022 hPa histMeanP=1019 hPa histMinWind=8 km/h humChart=True presChart=True providerIcon=True`
  - x86 (de, light): `limits: lang=de theme=light transTemp=Temperatur day0=Di cond0=Leichter Regen ...`;
    `published Berlin: 7°C, Leichter Regen ...`; `tomorrow: high 10°C, low 5°C, Bedeckt`
  - Dateien: chart-history-humidity.png, chart-history-pressure.png, provider_openmeteo.png neu in `data\thumbs\WorldWeather`.
- Paket: WorldWeather-1.2.0.999-MP139.mpe1, 37.534 B, SHA-256 03d86c745b86d370732089fa3c5990826a11a358cc82ef88254f57a03659567c
  (DLL 86.528 B).
