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
VERSION = (1, 0, 0, 999)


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
    msg = "World Weather (SharpDX) 1.0.0.999 targets MediaPortal 1.39. Other MP1 releases are unverified."
    dependency(deps, "MediaPortal", (1, 4, 0, 0), (1, 999, 999, 999), True, msg)
    dependency(deps, "Installer", (1, 4, 0, 0), (1, 999, 999, 999), True, msg)

    root.append(copy.deepcopy(ET.parse(SECTIONS).getroot()))

    general = ET.SubElement(root, "GeneralInfo")
    ET.SubElement(general, "Name").text = "World Weather (SharpDX) 1.0.0.999 (MP 1.39)"
    ET.SubElement(general, "Id").text = str(NS)
    ET.SubElement(general, "Author").text = "clean-room rebuild by gheitmann (successor of World Weather by Micropolis)"
    ET.SubElement(general, "HomePage").text = "https://github.com/gheitmann/WorldWeather"
    ET.SubElement(general, "ForumPage").text = "https://forum.team-mediaportal.com/threads/worldweather-plugin-v1-10-0-for-mediaportal-1-3-0-and-higher.102775/"
    ET.SubElement(general, "UpdateUrl")
    version(ET.SubElement(general, "Version"), *VERSION)
    ET.SubElement(general, "ExtensionDescription").text = (
        "World Weather (SharpDX) is a clean-room successor of the World Weather plugin (Micropolis) for "
        "MediaPortal 1.39: current conditions, 7-day forecast and 16-hour hourly forecast for a configured "
        "location from Open-Meteo (free, no API key), published as #WorldWeather.* skin properties "
        "(window ID 7977, compatible with the WorldWeather*.xml skin files of MediaPortal skins). "
        "Works in the 1.39 x86 and x64 clients.")
    ET.SubElement(general, "VersionDescription").text = (
        "1.0.0.999 (phase 1): clean-room rebuild, no code of the original closed-source plugin. "
        "Open-Meteo provider (current/daily/hourly), config dialog (location, coordinates, time zone, units, "
        "refresh interval) in MediaPortal Configuration, properties: Today*, ForecastDay0-6*, ForecastHour0-15*, "
        "Location/Provider/RefreshTime/View/ConditionView, condition icons mapped to AccuWeather-style numbers "
        "0..47 (day/night) using the skin's Weather/128x128 icon set. AnyCPU, .NET 4.7.2. Verified in the 1.39 "
        "x64 and x86 clients: plugin loads (window 7977, skin WorldWeather.xml), fetches live data for Berlin "
        "(7°C, Moderate drizzle, 8 km/h, 1021 hPa, 97%, icon 9, 16 hours, 7 days) and the skin BasicHome "
        "shows the temperature and the condition icon. Not yet implemented: maps, charts, images/slideshows, "
        "feeds, astronomy, calendar/holidays, history.")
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
