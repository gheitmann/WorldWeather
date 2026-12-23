#!/usr/bin/env python3
import json, pathlib, re
ROOT = pathlib.Path(__file__).resolve().parent.parent
MATRIX = pathlib.Path("C:/OpenCode/mp-tools/audit/skin_plugin_matrix.json")
SRC = pathlib.Path("C:/OpenCode/bg-mpt-upstream/Black Glass/WorldWeather.xml")
OUT = ROOT / "Skins"
X = {"posX","width","textureWidth","itemWidth","textXOff","textXOff2","textXOff3","IconXOff","spinWidth","spinPosX","buttonX","buttonwidth","thumbWidth","thumbPosX","scrollbarWidth"}
Y = {"posY","height","textureHeight","itemHeight","textYOff","textYOff2","textYOff3","IconYOff","spinHeight","spinPosY","buttonY","buttonheight","thumbHeight","thumbPosY","scrollbarHeight"}
TAG = re.compile(r"<([A-Za-z_][A-Za-z0-9_]*)>(\d+)</\1>")
def main():
    data = json.load(open(MATRIX, encoding="utf-8")); text = SRC.read_text(encoding="utf-8-sig"); made = 0
    for it in data["skins"]:
        s = it["skin"]; w, h = [int(x) for x in it["resolution"].split("x")]; sx, sy = w / 1280.0, h / 720.0
        out = text
        if sx != 1.0 or sy != 1.0:
            def repl(m):
                tag, v = m.group(1), int(m.group(2))
                if v == 0: return m.group(0)
                if tag in X: f = sx
                elif tag in Y: f = sy
                else: return m.group(0)
                return "<%s>%d</%s>" % (tag, max(1, int(round(v * f))), tag)
            out = TAG.sub(repl, out)
        base = pathlib.Path("C:/OpenCode/audit-full-x64/data/skin") / s
        lines = []
        for line in out.splitlines(True):
            low = line.lower()
            if ("<import>" in low or "<include" in low) and ".xml</" in low:
                name = re.search(r'([^<>/\s\\]+\.xml)', line)
                if name and not (base / name.group(1)).exists():
                    continue
            lines.append(line)
        d = OUT / s; d.mkdir(parents=True, exist_ok=True)
        (d / "WorldWeather.xml").write_text("".join(lines), encoding="utf-8"); made += 1
    print("total", made)
if __name__ == "__main__": main()
