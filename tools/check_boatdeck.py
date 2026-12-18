# Checks every [BoatDeck*] section as the game sees it (overlays merged): keys in the README, units, loads, variants, parts, meshes of parts, animations.
# py -I check_boatdeck.py "<root>|<root>..." README source_folder      a mod in a later root replaces the same mod in an earlier one; a root holds mod folders
import glob, os, re, sys
roots, readme, src = sys.argv[1].split("|"), sys.argv[2], sys.argv[3]
bad = 0
def fail(m):
    global bad; bad += 1; print("FAIL", m)
def raw(p):
    d, s = {}, None
    for l in open(p, encoding="utf-8-sig", errors="replace"):
        l = re.split(r";|//|#", l)[0].strip()
        m = re.match(r"\[(.+?)\]", l)
        if m: s = d.setdefault(m[1].lower(), {})
        elif "=" in l and s is not None: k, v = l.split("=", 1); s.setdefault(k.strip().lower(), v.strip())
    return d
def first(p): return open(p, encoding="utf-8-sig", errors="replace").readline()
mods = {os.path.basename(m).lower(): m for r in roots for m in sorted(glob.glob(r + "/*")) if os.path.isdir(m)}
files = [p for m in mods.values() for p in sorted(glob.glob(m + "/**/*.ini", recursive=True))]
V = {os.path.basename(p)[:-4].lower(): p for p in files if os.path.basename(os.path.dirname(p)).lower() == "vessels"}
A = {os.path.basename(p).lower(): p for p in files if os.path.basename(os.path.dirname(p)).lower() == "animations"}
cargo = {}
for p in files:
    if p.replace("\\", "/").lower().endswith("/systems/cargo.ini"): cargo.update(raw(p))
over = {}
for p in files:
    if p.lower().endswith("_variants.ini"): continue
    l = first(p)
    if l.startswith("#!extend"):
        for t in l[8:].split(","): over.setdefault(os.path.basename(t.strip()).lower()[:-4], []).append(p)
def merge(a, b):
    for s, kv in b.items():
        for k, v in kv.items(): a.setdefault(s, {}).setdefault(k, v)
    return a
cache = {}
def ini(name):
    if name in cache: return cache[name]
    p = V[name]; d = {}
    for o in over.get(name, []): merge(d, raw(o))
    l = first(p); m = re.match(r"#!(alias|extend)\s+(\S+)", l)
    merge(d, raw(p))
    if m:
        t = os.path.basename(m[2]).lower()[:-4]
        if t in V and V[t] != p: merge(d, raw(V[t]))
    cache[name] = d; return d
code = open(src + "/DeckReader.cs", encoding="utf-8").read(); doc = open(readme, encoding="utf-8").read()
for k in set(re.findall(r'readValue\(section, "(\w+)"', code)):
    if f"`{k}`" not in doc and f"`{k}1`" not in doc: fail(f"README lacks {k}")
for k in set(re.findall(r'boat \+ "(_\w+)"', code)):
    if f"`Boat1{k}`" not in doc: fail(f"README lacks Boat1{k}")
for k in set(re.findall(r'point \+ "(_\w+)"', code)):
    if f"`LaunchPoint1{k}`" not in doc: fail(f"README lacks LaunchPoint1{k}")
def submodels(d):
    if "submodels" in d: return {v.lower() for v in d["submodels"].values()}
    m = d.get("models", {}); n = int(re.match(r"\d+", m.get("numberofsubmodels", "0"))[0]); return {m.get(f"submodel{i+1}", "").lower() for i in range(n)}
def loadouts(d):
    for s in ("weaponsystems", "cargo"):
        a = d.get(s, {}).get("availableloadouts")
        if a: return [x.strip().lower() for x in a.split(",")] + (["empty"] if "cargo_empty" in d or any("empty" in q for q in d if q.startswith("weaponsystem")) else [])
    return []
def cargocheck(name, d):
    n = int(d.get("cargo", {}).get("numberofcargoslots", "0") or 0)
    for s in d:
        if not s.startswith("cargo_"): continue
        for k, v in d[s].items():
            if not re.match(r"slot\d+$", k): continue
            if int(k[4:]) > n or k not in d["cargo"]: fail(f"{name}: [{s}] {k} has no place")
            for x in v.split("|")[0].split(","):
                if x.strip().lower().startswith("cargo_") and x.strip().lower() not in cargo: fail(f"{name}: unknown cargo {x}")
assert len(re.findall(r"readValue\(section, ", code)) > 10
n = 0
for name in sorted(V):
    if name.endswith("_variants"): continue
    d = ini(name)
    for sec in [s for s in d if s.startswith(("boatdeck", "defaultboatdeck"))]:
        s = d[sec]; i = 0; subs = submodels(d)
        if "boat1" not in s: print(f"  {name} [{sec}] no boats"); continue
        n += 1; anims = {}                               # animation -> submodels it moves
        nref = int(re.match(r"\d*", d.get("animations", {}).get("numberofanimationreferences", "0"))[0] or 0)
        own = [d.get("animations", {}).get(f"animationfile_{j}", "").strip().lower() for j in range(1, nref + 1)]
        extra = [x.strip().lower() for x in s.get("animationfiles", "").split(",") if x.strip()]   # loaded by Boat Deck itself
        for v in own + extra:
            if v + ".ini" not in A: fail(f"{name}: animation file {v}"); continue
            af = raw(A[v + ".ini"])
            for a in [x.lower() for x in af.get("animations", {}).values()]:
                if a in af: anims[a] = {af[a][q].lower() for q in af[a] if re.match(r"sequence\d+_model$", q)}
        def anim(nm, what):
            if not nm: return
            if nm.lower() not in anims: fail(f"{name}: {what} {nm} is not in the ship's animation files"); return
            for mdl in anims[nm.lower()]:
                if mdl not in subs: fail(f"{name}: animation {nm} moves unknown submodel {mdl}")
        for k in ("openanimation", "closeanimation"): anim(s.get(k), k)
        for k, v in s.items():
            if re.match(r"launchpoint\d+_(launch|recovery)animation$", k): anim(v, k)
            if re.match(r"launchpoint\d+_area$", k) and not re.match(r"^\s*[\d.]+\s*,\s*[\d.]+\s*$", v): fail(f"{name}: {k}={v}")
        pts = sum(1 for k in s if re.match(r"launchpoint\d+$", k))
        while f"boat{i+1}" in s:
            i += 1; b = s[f"boat{i}"].lower(); g = lambda k, e="": s.get(f"boat{i}_{k}", e)
            if b not in V: fail(f"{name}: unit {b}"); continue
            bd = ini(b); cargocheck(b, bd); lo = loadouts(bd); want = [x.strip() for x in g("loads").split(",") if x.strip()]
            for x in want:
                f = x.split(":")[0].lower()
                if x.lower() not in lo and f not in V: fail(f"{name}: load {x}")
            if want and g("loadout", "default").lower() not in [x.lower() for x in want]: fail(f"{name}: first load {g('loadout')} is not in the list")
            if not want and len(lo) > 1 and g("loadout", "default").lower() not in lo: fail(f"{name}: loadout {g('loadout')} of {b}")
            if g("loadnames") and len(g("loadnames").split(",")) != len(want): fail(f"{name}: number of load names")
            var = raw(V[b + "_variants"]) if b + "_variants" in V else {}
            for x in filter(None, g("variant").split(",")):
                if x.strip().lower() not in var: fail(f"{name}: {b} has no {x}")
            for q in filter(None, [x.strip() for x in g("launchpoint").split(",")]):
                if not q.isdigit() or not 1 <= int(q) <= pts: fail(f"{name}: launch point {q}")
            parts = [[y.strip().lower() for y in x.split("+")] for x in g("parts").split(",") if x.strip()]; full = [x.strip().lower() for x in g("fullparts").split(",") if x.strip()]
            for x in [y for p in parts for y in p] + full:
                m = re.match(r"cargoslot(\d+)$", x)
                if m:
                    if int(m[1]) > int(d["cargo"]["numberofcargoslots"]): fail(f"{name}: {x}")
                elif x not in subs or x not in d: fail(f"{name}: part {x}")
                elif d[x].get("resourcesmeshfolder", "").startswith("assets/") and not any(os.path.exists(os.path.join(q, d[x]["resourcesmeshfolder"], d[x]["rootmesh"])) for q in mods.values()): fail(f"{name}: mesh of {x}")
            if g("showparts", "aboard").lower() not in ("aboard", "moving"): fail(f"{name}: ShowParts={g('showparts')}")
            if g("spawnheading") and not re.match(r"^-?[\d.]+$", g("spawnheading")): fail(f"{name}: SpawnHeading")
            if g("meetingpoint") and len(g("meetingpoint").split(",")) != 3: fail(f"{name}: MeetingPoint")
            if parts and len(parts) != int(g("count", 1)) and g("showparts").lower() != "moving": print(f"  note {name}: {len(parts)} parts for {g('count',1)} boats")
            for kind in ("launchanimations", "recoveryanimations"):
                lst = [x.strip() for x in g(kind).split(",")] if g(kind).strip() else []     # empty entries: places without one
                if lst and parts and len(lst) != len(parts): fail(f"{name}: {len(lst)} {kind} for {len(parts)} parts")
                for q, nm in enumerate(lst):
                    if not nm: continue
                    anim(nm, kind)
                    if parts and q < len(parts) and nm.lower() in anims and parts[q][0] not in anims[nm.lower()]: fail(f"{name}: {nm} does not move {parts[q][0]}")
                if lst: print(f"    {name} {kind}: {len(lst)} checked")
            print(f"  {name} [{sec}] {g('count',1)} x {b}, loads {want or lo}, parts {len(parts)}{' + full set' if full else ''}")
print(n, "deck section(s);", "ALL CHECKS PASSED" if not bad else f"{bad} PROBLEMS")
