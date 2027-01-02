# World Weather (SharpDX) for MediaPortal 1.39

## Original project

- Original repository: https://www.team-mediaportal.com/extensions/plugins/weather/world-weather
- Original author(s): Alexander Gola (Micropolis)
- Licence: The original source was never published; all rights in the original work remain with the author. This clean-room successor is licensed as stated in LICENSE.
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

Clean-room successor of the closed-source MediaPortal plugin **World Weather**
(Micropolis) for MediaPortal 1.39 (x86 + x64). It keeps the public skin contract
of the original — window ID **7977**, the `WorldWeather*.xml` skin files of the
MediaPortal skins, and the `#WorldWeather.*` skin properties — and uses
**Open-Meteo** (free, no API key, no expiring subscription) as weather source.

Status: **1.3.5.0 — the plugin ships its own configuration icon (globe with sun
and cloud, plus a greyed disabled variant), and the time zone label of the
configuration dialogue now reads `Time zone (e.g. Europe/Berlin or auto):`.**
Not a single line of the original obfuscated binaries was used.

## Version and package

| Item | Value |
|---|---|
| Version | **1.3.5.0** |
| Package | `dist/WorldWeather-1.3.5.0-MP139.mpe1` — 1 payload entry (DLL) + manifest, 64.879 B, SHA-256 `4b3626aba811a2152372249be50ae47f73f13c637f86cb251e4818d7a796c1ce` |
| Portable ZIP | `dist/WorldWeather-1.3.5.0-MP139-AnyCPU.zip` — plugin DLL, README and licence, no `Skins/` folder |
| Plugin | `%Plugins%\Windows\WorldWeather.dll` — AnyCPU, 119.296 B, .NET Framework 4.7.2 |
| Skin layouts | maintained by the skin projects (Titan, DefaultWideHD and the other 1.39 skins); no `%Skin%` files in the package |
| Dependency | none (uses the `Newtonsoft.Json.dll` shipped with MediaPortal 1.39) |

## Features

- **Weather providers:** `Provider` = `Open-Meteo` (default, no key) or `OpenWeatherMap` (API 2.5, own API key `OpenWeatherApiKey`). OpenWeatherMap maps current weather + 3-hour/5-day forecast (condition IDs → WMO scheme, day/night from icon, sunrise/sunset, visibility, 16 hourly slots, daily min/max/precipitation); requires an internet connection and a valid key from openweathermap.org.
- **Weather (Open-Meteo):** current conditions, 7-day daily forecast, 16-hour
  hourly forecast; WMO codes → English condition texts → icon numbers 0–47
  (AccuWeather style, day/night variants 32/34/30/28 → 31/33/29/27); icons
  resolved from the skin's folders (`Media\WorldWeather\Condition\<set>\high\`,
  fallback `Media\Weather\128x128\`) — no icon pack shipped.
- **Window & navigation:** window ID 7977, skin `WorldWeather.xml`; remote keys
  **left/right** cycle the view (`Condition`, `Image`, `Astronomy`, `Calendar`,
  `History`), **up/down** cycle the condition view (`Normal`, `Graphic`, `Hour`,
  `History`).
- **Location data:** local time/date of the location, time zone, coordinates
  (decimal + degrees with hemisphere), country, description, refresh date.
- **Astronomy:** sunrise/sunset, daylight/civil twilight times, sunshine
  duration, sun culmination, altitude/azimuth, distance, angular diameter;
  moonrise/moonset, culmination, altitude/azimuth, phase name + phase image
  (skin `Moon\high\<0..15>.png`), distance, diameter; zodiac with date range
  and image (skin `Astronomy\High\<sign>.png`).
- **Calendar:** today's date, ISO week, the next occurrence (date + weekday) of
  12 holidays (New Year, Epiphany, Maundy Thursday, Good Friday, Easter Sunday,
  Ascension Day, Whit Sunday, Corpus Christi, Assumption Day, All Saints' Day,
  Reformation Day, Christmas Day — Easter computed), 4 seasons, and up to
  **5 own calendar entries** (`dd.MM. | Description`).
- **Images:** up to **11 weather images** from URLs (cached 12 h in
  `<Thumbs>\WorldWeather\`, `ImageWeather0..10` + enabled + description), picture
  of the day, satellite image, starry sky image, geo clock image
  (skin `GeoClock\high\day|night.png`), image view properties.
- **Feeds:** up to **3 RSS/Atom feeds**, newest item (title + description,
  HTML stripped, 300 chars) as `Feed0..2Text`, feed title as
  `Feed0..2Description`; redirect handling incl. HTTP 308.
- **History:** same day of the last **5 years** from the Open-Meteo archive API —
  daily values (weather code, max/min temperature, precipitation, max wind) plus
  the hourly curve of each day for humidity (mean), pressure (min/max/mean) and
  wind (min); `HistoryYearNMinPressure/MaxPressure/MinMaxPressure` and
  `MinWindSpeed` are filled; averages and records with years; cached per day in
  `<Thumbs>\WorldWeather\history.json` (cache v2).
- **Charts:** generated PNG line charts (transparent background) in
  `<Thumbs>\WorldWeather\`: `chart-day.png` (7-day high/low), `chart-hour.png`
  (16-hour temperature), `chart-history.png` (5-year max/min),
  `chart-history-humidity.png`, `chart-history-pressure.png`; theme
  `ChartTheme` = `dark` (light labels) or `light` (dark labels), set in the
  config dialogue.
- **Translations:** all 67 `#WorldWeather.Translation*` labels in **English and
  German** (`Language` = `auto` | `en` | `de`; `auto` reads
  `MediaPortal.xml` → general/language). German also covers the WMO condition
  texts and weekday names.
- **Provider icons:** `provider_openmeteo.png` is generated into
  `<Thumbs>\WorldWeather\` and used for all `*ProviderImage` properties.

## Configuration (`%Config%\WorldWeather.xml`)

Edited in *MediaPortal Configuration > Plugins > World Weather* (tabs
*Weather* and *Images & feeds*):

| Field | Meaning |
|---|---|
| Enable weather updates, Refresh interval | master switch, minutes (1–1440, default 30) |
| Location name / Latitude / Longitude / Time zone | WGS84 decimal degrees (-90..90 / -180..180), IANA zone (e.g. `Europe/Berlin`) or `auto`; an invalid zone name, comma or space is rejected on Save |
| Wind unit / Pressure unit | Kmh, Ms, Mph, Kts / Hpa, Mmhg |
| Weather provider / API key | Open-Meteo, OpenWeatherMap / OpenWeatherMap key |
| Chart theme / Language | dark, light / auto, en, de |
| Weather images | one per line: `URL \| Description` (max 11) |
| Feeds | one URL per line (max 3) |
| Picture of the day / Satellite / Starry sky URL (+ description) | optional image URLs |
| Own calendar entries | one per line: `dd.MM. \| Description` (max 5) |

## Verification (MediaPortal 1.39, Ares skin)

| Check | Result |
|---|---|
| Build (MSBuild 18, .NET 4.7.2, AnyCPU) | 0 errors, `WorldWeather.dll` 75.264 B |
| Client **x64** (en, dark) | `WorldWeather.dll file version: 1.2.0.999`; `limits: lang=en theme=dark transTemp=Temperature day0=Tue cond0=Slight rain histMinP=1017 hPa histMaxP=1022 hPa histMeanP=1019 hPa histMinWind=8 km/h humChart=True presChart=True providerIcon=True` |
| Live weather | `published Berlin: 7°C, Slight rain, wind 8 km/h, pressure 1021 hPa, humidity 97%, icon 11; hours=16 days=7`; `today high 10°C, low 2°C … tomorrow: high 10°C, low 5°C, Overcast` |
| Extras | `week=51 zodiac=Sagittarius moon=Waxing crescent sunrise=08:10 sunset=15:52 dewpoint=7°C uv=0 visibility=6.7 km dayChart=True hourChart=True historyYears=5 historyChart=True feed0=tagesschau.de - Die Nachrichten der ARD feed0text="Hidden Champions" an der Börse … img0=true` |
| Files | `chart-day.png`, `chart-hour.png`, `chart-history.png`, `chart-history-humidity.png`, `chart-history-pressure.png`, `history.json`, `provider_openmeteo.png`, `ImageWeather0.jpg`, `PictureOfDay.jpg`, `Satellite.jpg`, `StarrySky.jpg` in `<Thumbs>\WorldWeather` |
| Client **x86** (de, light) | `limits: lang=de theme=light transTemp=Temperatur day0=Di cond0=Leichter Regen histMinP=1017 hPa histMaxP=1022 hPa histMeanP=1019 hPa histMinWind=8 km/h humChart=True presChart=True providerIcon=True`; `published Berlin: 7°C, Leichter Regen …`; `tomorrow: high 10°C, low 5°C, Bedeckt` |
| Skin | Ares BasicHome shows the temperature (7°C) and condition icon |
| Package | `WorldWeather-1.1.0.999-MP139.mpe1`: 1 file, 33.500 B, SHA-256 `ac92c9fd…7e3e`, metadata OK |

Limits of 1.1.0.999 removed in 1.2.0.999: chart theme selectable;
history humidity/pressure/wind from hourly archive data (properties + charts);
provider icon generated (own Open-Meteo badge instead of empty properties);
German translations (labels, conditions, weekday names). Remaining notes: the
original third-party provider icons (AccuWeather/Foreca/…) are not shipped;
`HistoryYearNMinMaxPressure` is the hourly mean of the day; chart images are
generated on refresh and need a writable Thumbs folder.

Origin: see `NOTICE.md`; the evaluated skin tag inventory is in
`docs/WORLDWEATHER-TAGS.md` and `docs/skin-tags.txt`.

## 1.3.5.0 — plugin icons and time zone label

Requested in the forum: pick icon 3 of the three drafts and word the time zone
label with `or auto`.

| Check | Result |
|---|---|
| Plugin icons | `[PluginIcons("WorldWeather.PluginIcon.png", "WorldWeather.PluginIconDisabled.png")]` on `WorldWeatherPlugin`; both icons are embedded resources (`Resources\PluginIcon.png` = draft 3, globe with sun and cloud, 100x100 ARGB; disabled variant = same alpha, desaturated). |
| Time zone label | `SetupForm`: `Time zone (e.g. Europe/Berlin or auto):` (label unchanged in width 160, x=12, y=190). |
| Probe (reflection against the built DLL 1.3.5.0) | `MediaPortal.Configuration.PluginIconsAttribute` with `ActivatedResourceName=WorldWeather.PluginIcon.png`, `DeactivatedResourceName=WorldWeather.PluginIconDisabled.png`; both streams decode to `100x100 Format32bppArgb`; label text `Time zone (e.g. Europe/Berlin or auto):`. |
| Build | `dotnet msbuild WorldWeather.csproj /p:Configuration=Release`: 0 errors (only the known MSB3270 x86/x64 reference warnings), `WorldWeather.dll` 119.296 B. |
| Package | `WorldWeather-1.3.5.0-MP139.mpe1`: DLL 119.296 B + manifest with Welcome/Install/Setup Complete sections and `InstallFiles`, 64.879 B, SHA-256 `4b3626ab…c1ce`; `verify_mpe1.py` OK; payload DLL identical to the build (SHA-256 `d72038d2…73f9c`). |

## 1.3.4.0 — configuration dialogue and time zone fallback

Reported in the forum: after installing 1.3.3.0 no weather appeared and the
configuration dialogue had no visible Save button (entered values were lost).

| Check | Result |
|---|---|
| Cause | `SetupForm` placed the Save/Close buttons at y=486 and the status line at y=492 inside the tab control (top 8, height 520); controls added after the tab control sit behind it, so the buttons were covered and unclickable while coordinates/time zone stayed unsaved. Without a saved location the plugin publishes no properties, so skins show the raw `#WorldWeather.*` tokens. |
| Fix | Tab control height 462; Save/Close at y=478 and status line at y=476, plus `BringToFront`. |
| Validation | Save rejects latitude outside -90..90 and longitude outside -180..180; time zone must be `auto`, `UTC`, `GMT` or `Area/Location` (no comma/space), otherwise a message box appears instead of saving. |
| Provider fallback | `OpenMeteo.BuildUrl` substitutes `auto` for syntactically invalid zones; `OpenMeteo.Fetch` retries once with `timezone=auto` when Open-Meteo rejects the configured zone, and the plugin logs `invalid time zone '…', using auto`. |
| Probe (x64, `Probe.exe` against the built DLL) | z-order reference: button inside TabControl bounds, added later → `hit=TabControl`. New dialogue: `button 'Save' bounds={X=376,Y=478,Width=100,Height=23} overlapsTab=False hitIsButton=True`, `'Close'` likewise, status label inside client area (`form 620x580`, client 614x551). |
| Probe (`IsValidTimeZone`) | `auto`/`AUTO`/`UTC`/`Europe/Berlin`/`America/Argentina/Buenos_Aires` → True; `Europe/Passau, auto` and empty → False; `Europe/Passau` passes the syntax check. |
| Live fetch (2027-01-02) | Passau 48.5667/13.4319: `Europe/Passau, auto` → `timezone=auto` in the URL and snapshot OK; `Europe/Berlin` → `timezone=Europe%2FBerlin`; unknown zone `Europe/Passau` → HTTP 400, retried with `auto`, snapshot OK (3.8 °C, time zone Europe/Berlin). |
| Package | `WorldWeather-1.3.4.0-MP139.mpe1`: DLL 95.232 B + manifest with Welcome/Install sections, 40.315 B, SHA-256 `b1d05357…6519`; manifest version 1.3.4.0, release date 2027-01-02. |

## 1.3.0.999 — OpenWeatherMap provider

| Check | Result |
|---|---|
| Build | 0 errors; `WorldWeather.dll` 92,672 B (AnyCPU, net472) |
| Parser (offline) | sample payloads: current temp 7.1 °C, feels 4.5, humidity 95 %, dew 6.4, pressure 1021 hPa, wind 8.2 m/s 190°, code 61 (light rain), day; 16 hourly slots; 2 days with min/max/precipitation; sunrise/sunset local; OWM IDs 200/232→95/96, 301→51, 500/502→61/63, 511→66, 522→81, 600→71, 611→66, 622→86, 741→48, 800→0, 801→1, 802→2, 804→3 |
| x64 client, Provider=Open-Meteo | `WorldWeather.dll file version: 1.3.0.999`; `published Berlin (Open-Meteo): 8°C, Slight rain, wind 9 km/h, pressure 1022 hPa, humidity 97%, icon 11; hours=16 days=7` |
| x86 client, Provider=OpenWeatherMap, empty key | `fetching weather for Berlin ... from OpenWeatherMap`; `refresh failed: OpenWeatherMap API key missing ...` (logged, no crash) |
| x86 client, Provider=OpenWeatherMap, dummy key | `refresh failed: HttpRequestException ... 401 (Unauthorized)` (logged, no crash) |
| x86 client, Provider=Open-Meteo (de, light) | `published Berlin (Open-Meteo): 8°C, Leichter Regen, wind 9 km/h, pressure 1022 hPa, humidity 97%, icon 11; hours=16 days=7` |

Not verified: a live OpenWeatherMap response (no valid API key available). History/astronomy/charts keep using Open-Meteo/own calculations; OpenWeatherMap daily days beyond today have no sunrise/sunset and no UV.

<!-- final-verification-screenshots -->
## Screenshots

Curated fullscreen screenshots from the MediaPortal 1.39 end-to-end verification (WorldWeather, x64, 1920x1080, seeded test data):

| Skin | View | Screenshot |
| --- | --- | --- |
| Apollo | Interaction state | ![WorldWeather - Apollo - Interaction state](docs/screenshots/x64-Apollo-interact-02.png) |
| Apollo | Main window | ![WorldWeather - Apollo - Main window](docs/screenshots/x64-Apollo-main-01.png) |
| Ares | Interaction state | ![WorldWeather - Ares - Interaction state](docs/screenshots/x64-Ares-interact-02.png) |
| Ares | Main window | ![WorldWeather - Ares - Main window](docs/screenshots/x64-Ares-main-01.png) |
