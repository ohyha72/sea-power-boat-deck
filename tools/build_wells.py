# Writes the well-deck animations of Boat Deck's example ships: a landing craft comes out through the stern gate, or goes
# back in. Run after build_anims.py, on the same folders.
# py -I build_wells.py <BoatDeck folder> <BoatDeckMoreShips folder>
#
# Most of these ships show no craft in their docks, so each gets one hidden LCM-8 model (a "lane") that is only seen while
# it moves: Boat1_ShowParts=Moving. The Mistral shows its own EDA-R and EDA-S, so those models move themselves.
# Positions are in model units (1 unit = 67.2 m). "stern" is the measured end of the hull at the waterline on the centreline.
import os, re, sys

boatdeck, more = sys.argv[1], sys.argv[2]

LCM8_HALF_LENGTH = 0.167
INSIDE = 0.30           # how far inside the stern the craft starts, from its centre
OUTSIDE = 0.22          # how far astern it ends, from its centre: about 4 m of water between craft and stern

LCM8_PART = """[{name}]
IsVisible=False
ResourcesMeshFolder=ships/usn_lcm8/
RootMesh=usn_lcm8
Mesh=usn_lcm8
ResourcesMaterialFolder=ships/usn_lcm8/
Material=usn_lcm8_mat
Position=0.00000,0.00000,{z:.5f}
Rotation=0,180,0
"""

# ship: folder, overlay, boat number, stern z, how the ship lists its submodels ("Submodels" section, or "Models" with the next number)
WELLS = {
    "usn_lpd_austin": (boatdeck, "usn_lpd_austin.ini", 1, -1.2114, ("Models", 28)),
    "usn_lha_tarawa": (boatdeck, "usn_lha_tarawa.ini", 1, -1.7929, ("Submodels",)),
    "usn_lha_tarawa_y2k": (more, "usn_lha_tarawa_y2k.ini", 1, -1.7929, ("Submodels",)),
    "usn_lhd_wasp": (more, "usn_lhd_wasp.ini", 1, -1.7493, ("Submodels",)),
    "ae_lhd_juan_carlos": (more, "ae_lhd_juan_carlos.ini", 1, -1.6150, ("Submodels",)),
    "ran_lhd_canberra": (more, "ran_lhd_canberra.ini", 1, -1.6150, ("Submodels",)),
    "ita_lhd_trieste": (more, "ita_lhd_trieste.ini", 1, -1.6116, ("Submodels",)),
    "ae_lpd_galicia": (more, "ae_lpd_galicia.ini", 1, -1.3548, ("Submodels",)),
}

def sequence(key, steps):
    out = ["[%s]" % key, "NumberOfSteps=%d" % len(steps)]
    for i, (t, p) in enumerate(steps, 1):
        out += ["Time%d=%g" % (i, t), "Position%d=%.5f,%.5f,%.5f" % ((i,) + p), "Smoothness%d=EaseInOut" % i]
    return out + [""]

def backwards(steps):
    total = steps[-1][0]
    return [(total - t, p) for t, p in reversed(steps)]

def write_file(folder, file, comment, animations):
    """animations: name -> list of (part, steps)."""
    out = ["# Boat Deck: " + comment, "", "[Animations]", "NumberOfAnimations=%d" % len(animations)]
    out += ["Animation%d=%s" % (i + 1, n) for i, n in enumerate(animations)] + [""]
    body = []
    for name, moves in animations.items():
        out += ["[%s]" % name, "NumberOfSequencesToPlay=%d" % len(moves)]
        for i, (part, steps) in enumerate(moves, 1):
            out += ["Sequence%d=%s_%s" % (i, name, part), "Sequence%d_Model=%s" % (i, part)]
            body += sequence("%s_%s" % (name, part), steps)
        out.append("")
    with open(os.path.join(folder, "animations", file + ".ini"), "w", encoding="utf-8", newline="\r\n") as f:
        f.write("\n".join(out + body))

def set_key(text, key, value):
    """Puts key=value in [DefaultBoatDeck], replacing it if it is there."""
    text = re.sub(r"\n%s=[^\n]*" % re.escape(key), "", text)
    line = re.search(r"\n\[DefaultBoatDeck\][^\n]*", text)
    return text[:line.end()] + "\n%s=%s" % (key, value) + text[line.end():]

def add_file(text, file):
    old = re.search(r"\nAnimationFiles=([^\n]*)", text)
    files = [f for f in (old.group(1).split(",") if old else []) if f.strip() and f.strip() != file] + [file]
    return set_key(text, "AnimationFiles", ",".join(files))

def flood_key(folder, boat):
    # The Workshop ships (Boat Deck More Ships) flood their dock with the mod Euromod Well Deck, if it is installed.
    return "\nBoat%d_FloodWellDeck=True" % boat if folder == more else ""

def read(path): return open(path, encoding="utf-8").read().replace("\r\n", "\n")
def write(path, text):
    with open(path, "w", encoding="utf-8", newline="\r\n") as f: f.write(text)

for ship, (folder, overlay, boat, stern, listing) in WELLS.items():
    part = "BD_Well_1"
    start = stern + INSIDE
    gate = stern - LCM8_HALF_LENGTH             # the craft's inner end just clear of the stern
    end = stern - OUTSIDE
    launch = [(0, (0.0, 0.0, start)), (25, (0.0, 0.0, gate)), (35, (0.0, 0.0, end))]
    file = "boatdeck_%s_well" % ship
    write_file(folder, file, "well deck of %s. The landing craft comes out through the stern, or goes back in." % ship,
               {"Launch_" + part: [(part, launch)], "Recover_" + part: [(part, backwards(launch))]})

    path = os.path.join(folder, "vessels_overwrite", overlay)
    text = read(path)
    for key in ("Parts", "ShowParts", "LaunchAnimations", "RecoveryAnimations", "FloodWellDeck"):
        text = re.sub(r"\nBoat%d_%s=[^\n]*" % (boat, key), "", text)
    line = re.search(r"\nBoat%d_Loadout=[^\n]*" % boat, text) or re.search(r"\nBoat%d=[^\n]*" % boat, text)
    text = text[:line.end()] + ("\nBoat{b}_Parts={p}\nBoat{b}_ShowParts=Moving\nBoat{b}_LaunchAnimations=Launch_{p}\n"
                                "Boat{b}_RecoveryAnimations=Recover_{p}").format(b=boat, p=part) \
                                + flood_key(folder, boat) + text[line.end():]
    text = add_file(text, file)

    # the hidden model
    text = re.sub(r"\n\[%s\]\n(?:[^\[\n][^\n]*\n|\n)*" % part, "\n", text)
    text = re.sub(r"\n(SubModel\d+|BoatDeckWell1)=%s" % part, "", text)
    if listing[0] == "Models":
        number = listing[1]
        text = re.sub(r"\nNumberOfSubModels=\d+", "\nNumberOfSubModels=%d" % number, text)
        line = re.search(r"\nSubModel%d=[^\n]*" % (number - 1), text)
        text = text[:line.end()] + "\nSubModel%d=%s" % (number, part) + text[line.end():]
    else:
        section = re.search(r"\n\[Submodels\][^\n]*", text)
        if section: text = text[:section.end()] + "\nBoatDeckWell1=" + part + text[section.end():]
        else: text = text.rstrip("\n") + "\n\n[Submodels]\nBoatDeckWell1=" + part + "\n"
    text = text.rstrip("\n") + "\n\n" + LCM8_PART.format(name=part, z=start)
    write(path, text)
    print(ship, "well lane ->", file)

# The Mistral's own EDA-R and EDA-S. Their models are made in place (origin at the ship's centre), so they move from 0,0,0.
# Centres and the stern measured from the model: stern -1.4693; EDA-R centre -0.7309, EDA-S centre -1.1831.
MISTRAL_STERN = -1.4693
def mistral(centre, half_length, seconds):
    out_of_gate = MISTRAL_STERN - half_length - 0.02 - centre
    end = MISTRAL_STERN - 0.25 - centre
    return [(0, (0.0, 0.0, 0.0)), (seconds, (0.0, 0.0, out_of_gate)), (seconds + 8, (0.0, -0.025, end))]

craft = {
    1: ("Edar", ["Edar_coque", "Edar_details", "Edar_ecran", "Edar_glass"], mistral(-0.7309, 0.2276, 45)),
    2: ("Edas", ["Edas_coque", "Edas_ecran", "Edas_glass"], mistral(-1.1831, 0.1905, 30)),
}
animations = {}
for boat, (name, parts, steps) in craft.items():
    animations["Launch_" + name] = [(p, steps) for p in parts]
    animations["Recover_" + name] = [(p, backwards(steps)) for p in parts]
write_file(more, "boatdeck_fr_lhd_mistral", "well deck of fr_lhd_mistral. The EDA-R and EDA-S come out through the stern, or go back in.", animations)
path = os.path.join(more, "vessels_overwrite", "fr_lhd_mistral.ini")
text = read(path)
for boat, (name, parts, _) in craft.items():
    for key in ("LaunchAnimations", "RecoveryAnimations", "SpawnHeading", "FloodWellDeck"):
        text = re.sub(r"\nBoat%d_%s=[^\n]*" % (boat, key), "", text)
    line = re.search(r"\nBoat%d_Parts=[^\n]*" % boat, text)
    # the models sit along the ship, so the real craft would face its stern; turn it to leave pointing away
    text = text[:line.end()] + "\nBoat{b}_LaunchAnimations=Launch_{n}\nBoat{b}_RecoveryAnimations=Recover_{n}\nBoat{b}_SpawnHeading=180".format(b=boat, n=name) + flood_key(more, boat) + text[line.end():]
text = add_file(text, "boatdeck_fr_lhd_mistral")
write(path, text)
print("fr_lhd_mistral EDA-R, EDA-S -> boatdeck_fr_lhd_mistral")

# The older Galicia: its LCM-8s and three of its LCVPs are in the dock.
path = os.path.join(more, "vessels_overwrite", "ae_lsd_galicia.ini")
text = re.sub(r"\nBoat\d_FloodWellDeck=[^\n]*", "", read(path))
for boat in (1, 2):
    line = re.search(r"\nBoat%d_Parts=[^\n]*" % boat, text)
    text = text[:line.end()] + flood_key(more, boat) + text[line.end():]
write(path, text)
print("ae_lsd_galicia: dock flooded for both types")
