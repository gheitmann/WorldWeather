# -*- coding: utf-8 -*-
"""Builds the MediaPortalExtension.xml template for World Weather (SharpDX) 1.0.0.999 (MP 1.39)."""
from __future__ import annotations

import copy
import os
import uuid
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OTHER = os.path.join(ROOT, "_other")
SECTIONS = os.path.join(ROOT, "packaging", "sections.xml")
OUT = os.path.join(ROOT, "packaging", "template.xml")
NS = uuid.UUID("6b1c9e4d-2a7f-4d3e-9f5a-8c0b1d2e3f4a")
VERSION = (1, 2, 0, 999)


def relpath(path):
    return os.path.relpath(path, ROOT).replace(os.sep, "/")


def version(parent, major, minor, build, revision):
    for tag, value in (("Major", major), ("Minor", minor), ("Build", build), ("Revision", revision)):
        ET.SubElement(parent, tag).text = str(value)
    return parent


def dependency(items, kind, minimum, maximum, warn_only, message):
    item = ET.SubElement(items, "DependencyItem")
    ET.SubElement(item, "Type").text = kind
    ET.SubElement(item, "Id")
    version(ET.SubElement(item, "MinVersion"), *minimum)
    version(ET.SubElement(item, "MaxVersion"), *maximum)
    ET.SubElement(item, "WarnOnly").text = "true" if warn_only else "false"
    ET.SubElement(item, "Message").text = message
    ET.SubElement(item, "Name").text = kind
    ET.SubElement(item, "Condition").text = "None"


def main():
    files = []
    for dirpath, _, names in os.walk(OTHER):
        for name in sorted(names):
            full = os.path.join(dirpath, name)
            dest = os.path.relpath(full, OTHER).replace(os.sep, "\\")
            files.append((relpath(full), dest))
    files.sort(key=lambda f: f[1].lower())

    root = ET.Element("PackageClass")
    ET.SubElement(root, "Version").text = "2.0"

    deps = ET.SubElement(ET.SubElement(root, "Dependencies"), "Items")
    msg = "World Weather (SharpDX) 1.2.0.999 targets MediaPortal 1.39. Other MP1 releases are unverified."
    dependency(deps, "MediaPortal", (1, 4, 0, 0), (1, 999, 999, 999), True, msg)
    dependency(deps, "Installer", (1, 4, 0, 0), (1, 999, 999, 999), True, msg)

    root.append(copy.deepcopy(ET.parse(SECTIONS).getroot()))

    general = ET.SubElement(root, "GeneralInfo")
    ET.SubElement(general, "Name").text = "World Weather (SharpDX) 1.2.0.999 (MP 1.39)"
    ET.SubElement(general, "Id").text = str(NS)
    ET.SubElement(general, "Author").text = "clean-room rebuild by gheitmann (successor of World Weather by Micropolis)"
    ET.SubElement(general, "HomePage").text = "https://github.com/gheitmann/WorldWeather"
    ET.SubElement(general, "ForumPage").text = "https://forum.team-mediaportal.com/threads/worldweather-plugin-v1-10-0-for-mediaportal-1-3-0-and-higher.102775/"
    ET.SubElement(general, "UpdateUrl")
    version(ET.SubElement(general, "Version"), *VERSION)
    ET.SubElement(general, "ExtensionDescription").text = (
        "World Weather (SharpDX) is a clean-room successor of the World Weather plugin (Micropolis) for "
        "MediaPortal 1.39 (x86 + x64): current conditions, 7-day forecast and 16-hour hourly forecast from "
        "Open-Meteo (free, no API key), weather images/slideshows (URLs), RSS/Atom weather feeds, sun and "
        "moon astronomy (rise/set, culmination, altitude/azimuth, moon phase, zodiac), calendar with holidays "
        "and seasons, own calendar entries, 5-year history (Open-Meteo archive), temperature charts and a "
        "geo clock - published as #WorldWeather.* skin properties (window ID 7977, compatible with the "
        "WorldWeather*.xml skin files of MediaPortal skins).")
    ET.SubElement(general, "VersionDescription").text = (
        "1.2.0.999: removes the known limits of 1.1.0.999. History now also downloads the hourly data of the "
        "five archive days (relative humidity, pressure, wind): HistoryYearNMaxPressure / MinPressure / "
        "MinMaxPressure (hourly mean) and MinWindSpeed are filled, plus two new charts (chart-history-humidity.png, "
        "chart-history-pressure.png). Chart theme selectable (ChartTheme dark|light, config dialogue), provider "
        "icons generated (provider_openmeteo.png for all *ProviderImage properties), language selectable "
        "(Language auto|en|de; German translations for all 67 Translation* labels, WMO condition texts and "
        "weekday names; auto reads MediaPortal.xml general/language). Plus everything from 1.1.0.999 (Open-Meteo "
        "current/daily/hourly, images from URLs, RSS/Atom feeds with redirect handling, sun/moon astronomy, "
        "zodiac, calendar with holidays/seasons/own entries, 5-year history, PNG charts, geo clock, in-window "
        "navigation). AnyCPU, .NET 4.7.2, one file %Plugins% Windows WorldWeather.dll. Verified in "
        "MediaPortal 1.39 x64 (lang=en, theme=dark) and x86 (lang=de, theme=light): loads (window 7977), live "
        "data Berlin, history pressure 1017/1022/1019 hPa, min wind 8 km/h, humidity + pressure charts created, "
        "provider icon set, German labels (Temperatur, Di, Leichter Regen).")
    ET.SubElement(general, "DevelopmentStatus").text = "Stable"
    ET.SubElement(general, "OnlineLocation")
    ET.SubElement(general, "ReleaseDate").text = "2026-12-15T00:00:00"
    ET.SubElement(general, "Tags").text = "weather,open-meteo,worldweather,sharpdx"
    ET.SubElement(general, "Location")
    ET.SubElement(general, "PlatformCompatibility").text = "AnyCPU"

    params = ET.SubElement(ET.SubElement(general, "Params"), "Items")
    for name, value, kind in (("Icon", "", "File"),
                              ("Online Icon", "", "String"),
                              ("Configuration file", "", "Template"),
                              ("Online Screenshots", "", "String"),
                              ("Force to uninstall on update", "no", "Bool")):
        param = ET.SubElement(params, "SectionParam", Name=name)
        ET.SubElement(param, "Value").text = value
        ET.SubElement(param, "ValueType").text = kind

    items = ET.SubElement(ET.SubElement(root, "Groups"), "Items")
    group = ET.SubElement(items, "GroupItem", Name="Default")
    ET.SubElement(group, "ParentGroup")
    ET.SubElement(group, "DisplayName").text = "Main"
    ET.SubElement(group, "DefaulChecked").text = "true"
    ET.SubElement(group, "Description").text = "World Weather plugin"
    file_items = ET.SubElement(ET.SubElement(group, "Files"), "Items")
    for local, destination in files:
        name = os.path.basename(local)
        item = ET.SubElement(file_items, "FileItem", InstallType="CopyFile",
                             SystemFile="false", Modified="true")
        ET.SubElement(item, "Param1")
        ET.SubElement(item, "UpdateOption").text = "AlwaysOverwrite"
        ET.SubElement(item, "LocalFileName").text = local
        uid = uuid.uuid5(NS, local)
        ET.SubElement(item, "ZipFileName").text = "Installer{CopyFile}\\{%s}-%s" % (uid, name)
        ET.SubElement(item, "DestinationFilename").text = destination

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    ET.ElementTree(root).write(OUT, encoding="utf-8", xml_declaration=True)
    print("%d payload entries -> %s" % (len(files), OUT))


if __name__ == "__main__":
    main()
