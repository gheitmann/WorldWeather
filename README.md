# World Weather (SharpDX) for MediaPortal 1.39

Clean-room successor of the closed-source MediaPortal plugin **World Weather**
(Micropolis) for MediaPortal 1.39 (x86 + x64). It keeps the public skin contract
of the original — window ID **7977**, the `WorldWeather*.xml` skin files of the
MediaPortal skins, and the `#WorldWeather.*` skin properties — and uses
**Open-Meteo** (free, no API key, no expiring subscription) as weather source.

Status: **phase 1** (core weather) — current conditions, 7-day forecast,
16-hour hourly forecast, configuration dialog, properties.

## Version and package

| Item | Value |
|---|---|
| Version | **1.0.0.999** |
| Package | `dist/WorldWeather-1.0.0.999-MP139.mpe1` — 1 file, 16.586 B, SHA-256 `51d75a2dee3b5c662bfd7c1271510086a5644a3a3599249669d04f3375865834` |
| Plugin | `%Plugins%\Windows\WorldWeather.dll` — AnyCPU, 32.768 B, .NET Framework 4.7.2 |
| Dependency | none (uses the `Newtonsoft.Json.dll` shipped with MediaPortal 1.39) |

## Configuration (`%Config%\WorldWeather.xml`)

Edited in *MediaPortal Configuration > Plugins > World Weather*:

| Field | Meaning |
|---|---|
| Enable weather updates | master switch |
| Location name / Latitude / Longitude | WGS84 decimal degrees (e.g. Berlin 52.52, 13.41) |
| Time zone | IANA name (e.g. `Europe/Berlin`) or `auto` |
| Wind unit | Kmh, Ms, Mph, Kts |
| Pressure unit | Hpa, Mmhg |
| Refresh interval | minutes (1–1440, default 30) |

Example:

```xml
<WorldWeather Enabled="true" RefreshMinutes="30" ActiveLocation="0" IconCollection="Default">
  <Locations>
    <Location Name="Berlin" Latitude="52.52" Longitude="13.41" TimeZone="Europe/Berlin" Country="DE" Wind="Kmh" Pressure="Hpa" Precipitation="Millimeter" />
  </Locations>
</WorldWeather>
```

## Implemented skin properties (phase 1)

- General: `Location`, `Provider`, `ForecastProvider` (`Open-Meteo`), `RefreshTime`, `View` (`Condition`), `ConditionView` (`Normal`)
- Current: `TodayTemperature`, `TodayTemperatureFeelsLike`, `TodayCondition`, `TodayIconNumber`, `TodayIconImage` (and `…V2`),
  `TodayHumidity` (`97%`), `TodayPressure` (`1021 hPa`), `TodayBarometricPressure`, `TodayDewPoint`, `TodayPrecipitation` (`0.00 mm`),
  `TodayWindSpeed` (`8 km/h`), `TodayWindDirection` (`W`), `TodayWindDirectionDegree`, `TodayWindDirectionImage`, `TodayCloudCoverage`
- Daily `ForecastDay0..6`: `Day`, `Date`, `High`, `Low`, `Condition`, `IconNumber`, `IconImage`
- Hourly `ForecastHour0..15`: `StartTime`, `StartDate`, `StartDay`, `Temperature`, `Condition`, `IconNumber`, `IconImage`,
  `Humidity`, `Pressure`, `Precipitation`, `CloudCoverage`, `WindSpeed`, `WindDirection`, `WindDirectionDegree`, `WindDirectionImage`

Formats follow the original conventions (`12°C`, `8 km/h`, `1021 hPa`, `0.00 mm`,
`97%`, ISO 3166 condition icon numbers 0–47 in AccuWeather style with day/night
variants for 32/34/30/28). Icons are taken from the skin's icon folder
(`Media\WorldWeather\Condition\<set>\high\`, fallback `Media\Weather\128x128\`)
so no icon set is shipped.

The full inventory of tags used by the skins (606 unique tokens, 248 families)
is in `docs/WORLDWEATHER-TAGS.md` / `docs/skin-tags.txt`; it drives the next
phases (maps, charts, images/slideshows, feeds, astronomy, calendar/holidays,
history).

## Verification

| Check | Result |
|---|---|
| Build (MSBuild 18, .NET 4.7.2, AnyCPU) | 0 errors, `WorldWeather.dll` 32.768 B |
| Client x64 (Ares skin, window 7977) | loads: `PluginManager: '…\Plugins\windows\WorldWeather.dll' file version: 1.0.0.999`; `WorldWeather: Init (window 7977, skin loaded=True, locations=1, enabled=True, active=0)` |
| Live fetch (Open-Meteo, Berlin) x64 | `WorldWeather: published Berlin: 7°C, Moderate drizzle, wind 8 km/h, pressure 1021 hPa, humidity 97%, icon 9; hours=16 days=7`; `today high 10°C, low 2°C, condition Slight rain; tomorrow: high 10°C, low 5°C, Overcast` |
| Client x86 | same log lines, `End loading` 117 ms, `published Berlin: 7°C … icon 9; hours=16 days=7` |
| Skin rendering | Ares BasicHome weather widget shows **7°C** and the matching drizzle icon (screenshot `mp-tools/ww_x64b.png`) |
| Package | `WorldWeather-1.0.0.999-MP139.mpe1`: 1 file, 16.586 B, SHA-256 `51d75a2d…5834`, MPE metadata OK |

Not yet implemented (planned): weather maps, charts, images/slideshows, weather
feeds, astronomy/starry sky/zodiac, calendar/holidays/seasons, history years,
multi-location switching UI/buttons inside the window, translations.

## Roadmap

| Phase | Content |
|---|---|
| 1 (done) | Open-Meteo core, config dialog, properties, window 7977 |
| 2 | Images/slideshows (URLs), GeoClock, sun/moon/astronomy, translations/refresh button |
| 3 | Charts, feeds, calendar/holidays, maps, history, multi-location UI |
| 4 | optional second provider (API key), package polish, releases |

Origin: see `NOTICE.md`.
