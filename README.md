# World Weather (SharpDX) for MediaPortal 1.39

Clean-room successor of the closed-source MediaPortal plugin **World Weather**
(Micropolis) for MediaPortal 1.39 (x86 + x64). It keeps the public skin contract
of the original — window ID **7977**, the `WorldWeather*.xml` skin files of the
MediaPortal skins, and the `#WorldWeather.*` skin properties — and uses
**Open-Meteo** (free, no API key, no expiring subscription) as weather source.

Status: **1.1.0.999 — feature set complete.** Not a single line of the original
obfuscated binaries was used.

## Version and package

| Item | Value |
|---|---|
| Version | **1.1.0.999** |
| Package | `dist/WorldWeather-1.1.0.999-MP139.mpe1` — 1 file, 33.500 B, SHA-256 `ac92c9fd4cf98fa91caefdf755a63fa23c654de04134eed883cfae62b54c7e3e` |
| Plugin | `%Plugins%\Windows\WorldWeather.dll` — AnyCPU, 75.264 B, .NET Framework 4.7.2 |
| Dependency | none (uses the `Newtonsoft.Json.dll` shipped with MediaPortal 1.39) |

## Features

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
- **History:** same day of the last **5 years** from the Open-Meteo archive API
  (weather code, max/min temperature, precipitation, max wind), averages and
  records (with years), cached per day in `<Thumbs>\WorldWeather\history.json`.
- **Charts:** generated PNG line charts (transparent background, dark-skin
  friendly labels) in `<Thumbs>\WorldWeather\`: `chart-day.png` (7-day high/low),
  `chart-hour.png` (16-hour temperature), `chart-history.png` (5-year max/min).
- **Translations:** all 67 `#WorldWeather.Translation*` labels in English.

## Configuration (`%Config%\WorldWeather.xml`)

Edited in *MediaPortal Configuration > Plugins > World Weather* (tabs
*Weather* and *Images & feeds*):

| Field | Meaning |
|---|---|
| Enable weather updates, Refresh interval | master switch, minutes (1–1440, default 30) |
| Location name / Latitude / Longitude / Time zone | WGS84 decimal degrees, IANA zone or `auto` |
| Wind unit / Pressure unit | Kmh, Ms, Mph, Kts / Hpa, Mmhg |
| Weather images | one per line: `URL \| Description` (max 11) |
| Feeds | one URL per line (max 3) |
| Picture of the day / Satellite / Starry sky URL (+ description) | optional image URLs |
| Own calendar entries | one per line: `dd.MM. \| Description` (max 5) |

## Verification (MediaPortal 1.39, Ares skin)

| Check | Result |
|---|---|
| Build (MSBuild 18, .NET 4.7.2, AnyCPU) | 0 errors, `WorldWeather.dll` 75.264 B |
| Client **x64** | `WorldWeather.dll file version: 1.1.0.999`; `Init (window 7977, skin loaded=True, locations=1, enabled=True, active=0)` |
| Live weather | `published Berlin: 7°C, Slight rain, wind 8 km/h, pressure 1021 hPa, humidity 97%, icon 11; hours=16 days=7`; `today high 10°C, low 2°C … tomorrow: high 10°C, low 5°C, Overcast` |
| Extras | `week=51 zodiac=Sagittarius moon=Waxing crescent sunrise=08:10 sunset=15:52 dewpoint=7°C uv=0 visibility=6.7 km dayChart=True hourChart=True historyYears=5 historyChart=True feed0=tagesschau.de - Die Nachrichten der ARD feed0text="Hidden Champions" an der Börse … img0=true` |
| Files | `chart-day.png`, `chart-hour.png`, `chart-history.png`, `history.json`, `ImageWeather0.jpg`, `PictureOfDay.jpg`, `Satellite.jpg`, `StarrySky.jpg` in `<Thumbs>\WorldWeather` |
| Client **x86** | same results, `End loading` 279 ms, `file version: 1.1.0.999` |
| Skin | Ares BasicHome shows the temperature (7°C) and condition icon |
| Package | `WorldWeather-1.1.0.999-MP139.mpe1`: 1 file, 33.500 B, SHA-256 `ac92c9fd…7e3e`, metadata OK |

Known limits: chart colours are tuned for dark skins; history values for
humidity/pressure are not available from the daily archive API (properties stay
empty); provider icons (AccuWeather/Foreca/…) are not shipped; translations are
English only; the original history sensor-style properties (min/max pressure,
min wind) stay empty.

Origin: see `NOTICE.md`; the evaluated skin tag inventory is in
`docs/WORLDWEATHER-TAGS.md` and `docs/skin-tags.txt`.
