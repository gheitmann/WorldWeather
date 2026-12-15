using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using MediaPortal.Configuration;

namespace WorldWeather
{
  /// <summary>Sprachschicht (en/de) fuer Uebersetzungs-Properties, Wettertexte und Wochentage.</summary>
  public static class Lang
  {
    public static string Language = "en";

    public static void Init(string setting)
    {
      string lang = (setting ?? "auto").Trim().ToLowerInvariant();
      if (lang == "auto" || lang == "" || lang == "default")
      {
        lang = "en";
        try
        {
          string mp = Config.GetFile(Config.Dir.Config, "MediaPortal.xml");
          if (File.Exists(mp))
          {
            var doc = new XmlDocument();
            doc.Load(mp);
            XmlNode n = doc.SelectSingleNode("/profile/section[@name='general']/entry[@name='language']");
            if (n != null)
            {
              string v = (n.InnerText ?? "").Trim().ToLowerInvariant();
              if (v.StartsWith("de") || v == "german" || v == "deutsch") lang = "de";
              else if (v.StartsWith("en") || v == "english") lang = "en";
              else lang = "en";
            }
          }
        }
        catch (Exception) { lang = "en"; }
      }
      Language = lang.StartsWith("de") ? "de" : "en";
    }

    public static CultureInfo Culture
    {
      get { return Language == "de" ? new CultureInfo("de-DE") : CultureInfo.InvariantCulture; }
    }

    public static string DayName(DateTime d)
    {
      return d.ToString("ddd", Culture);
    }

    private static readonly string[] CondEn =
    {
      "Clear sky","Mainly clear","Partly cloudy","Overcast","","","","","","","","","","","","","","","","","",
      "","","","","","","","","","","","","","","","","","","","","","","Fog","Depositing rime fog","","","",
      "Light drizzle","Moderate drizzle","Dense drizzle","Light freezing drizzle","Dense freezing drizzle","","","","",
      "Slight rain","Moderate rain","Heavy rain","Light freezing rain","Heavy freezing rain","","","","","","",
      "Slight snow fall","Moderate snow fall","Heavy snow fall","","Snow grains","","","","","","Slight rain showers","Moderate rain showers","Violent rain showers","","","Slight snow showers","Heavy snow showers","","","","","","","","","Thunderstorm","","Thunderstorm with slight hail","","Thunderstorm with heavy hail"
    };

    private static readonly Dictionary<int, string> CondDe = new Dictionary<int, string>
    {
      {0,"Klarer Himmel"},{1,"Ueberwiegend klar"},{2,"Teilweise bewoelkt"},{3,"Bedeckt"},{45,"Nebel"},{48,"Reifnebel"},
      {51,"Leichter Nieselregen"},{53,"Maessiger Nieselregen"},{55,"Dichter Nieselregen"},{56,"Leichter gefrierender Niesel"},{57,"Dichter gefrierender Niesel"},
      {61,"Leichter Regen"},{63,"Maessiger Regen"},{65,"Starker Regen"},{66,"Leichter gefrierender Regen"},{67,"Starker gefrierender Regen"},
      {71,"Leichter Schneefall"},{73,"Maessiger Schneefall"},{75,"Starker Schneefall"},{77,"Schneegriesel"},
      {80,"Leichte Regenschauer"},{81,"Maessige Regenschauer"},{82,"Starke Regenschauer"},{85,"Leichte Schneeschauer"},{86,"Starke Schneeschauer"},
      {95,"Gewitter"},{96,"Gewitter mit leichtem Hagel"},{99,"Gewitter mit schwerem Hagel"}
    };

    public static string Condition(int code)
    {
      if (Language == "de")
      {
        string de;
        if (CondDe.TryGetValue(code, out de)) return de;
      }
      return Wmo.ConditionEn(code);
    }

    private static readonly Dictionary<string, string> De = new Dictionary<string, string>
    {
      {"AllSaintsDay","Allerheiligen"},{"AscensionDay","Christi Himmelfahrt"},{"AssumptionDay","Mariä Himmelfahrt"},
      {"AutumnSeason","Herbstanfang"},{"BarometricPressure","Luftdruck (barometrisch)"},{"Chart","Diagramm"},
      {"ChristmasDay","1. Weihnachtstag"},{"CivilTwilightEvening","Bürgerliche Dämmerung (abends)"},
      {"CivilTwilightMorning","Bürgerliche Dämmerung (morgens)"},{"CloudCoverage","Bewölkung"},{"Condition","Wetterzustand"},
      {"CorpusChristi","Fronleichnam"},{"CurrentCondition","Aktueller Zustand"},{"Day","Tag"},{"Daylight","Tageslicht"},
      {"DewPoint","Taupunkt"},{"EasterSunday","Ostersonntag"},{"Epiphany","Heilige Drei Könige"},{"Feed","Wetter-Feed"},
      {"ForecastCondition","Vorhersage-Zustand"},{"GeoClock","Geouhr"},{"GoodFriday","Karfreitag"},{"Holiday","Feiertag"},
      {"HolyThursday","Gründonnerstag"},{"Humidity","Luftfeuchte"},{"Location","Ort"},{"MoonAltitude","Mondhöhe"},
      {"MoonAzimuth","Mondazimut"},{"MoonCulmination","Mondkulmination"},{"MoonDiameter","Monddurchmesser"},
      {"MoonDistance","Mondentfernung"},{"MoonPhase","Mondphase"},{"Moonrise","Mondaufgang"},{"Moonset","Monduntergang"},
      {"NewYear","Neujahr"},{"PictureOfDay","Bild des Tages"},{"Precipitation","Niederschlag"},{"Pressure","Luftdruck"},
      {"Provider","Anbieter"},{"ReformationDay","Reformationstag"},{"RefreshDateTime","Letzte Aktualisierung"},
      {"SatelliteImage","Satellitenbild"},{"Season","Jahreszeit"},{"SpringSeason","Frühlingsanfang"},{"StarrySky","Sternenhimmel"},
      {"SummerSeason","Sommeranfang"},{"SunAltitude","Sonnenhöhe"},{"SunAzimuth","Sonnenazimut"},
      {"SunCulmination","Sonnenkulmination"},{"SunDiameter","Sonnendurchmesser"},{"SunDistance","Sonnenentfernung"},
      {"Sunrise","Sonnenaufgang"},{"Sunset","Sonnenuntergang"},{"SunshineDuration","Sonnenscheindauer"},{"Temperature","Temperatur"},
      {"TemperatureFeelsLike","Gefühlte Temperatur"},{"UVIndex","UV-Index"},{"Visibility","Sichtweite"},{"Week","Woche"},
      {"WhitSunday","Pfingstsonntag"},{"Wind","Wind"},{"WindSpeed","Windgeschwindigkeit"},{"WinterSeason","Winteranfang"},{"Zodiac","Sternzeichen"}
    };

    public static string T(string key, string english)
    {
      if (Language == "de")
      {
        string de;
        if (De.TryGetValue(key, out de)) return de;
      }
      return english;
    }
  }
}
