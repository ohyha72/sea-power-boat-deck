# Writes the davit and crane animations of Boat Deck's example ships, and the keys that use them.
# py -I build_anims.py <BoatDeck folder> <BoatDeckMoreShips folder>
# Positions are in model units (1 unit = 67.2 m); the "out" x values are measured hull half-widths + half a boat + about 0.8 m.
import os, re, sys

boatdeck, more = sys.argv[1], sys.argv[2]

def boat(name, stowed, out_x, lift_y=None, lift=10, swing=20, lower=40):
    """Lift (if lift_y is given), swing or carry over the side, lower to the water. The recovery is the same, backwards."""
    x, y, z = stowed
    points = [(x, y, z)]
    times = [0]
    if lift_y is not None:
        points.append((x, lift_y, z)); times.append(times[-1] + lift)
    points.append((out_x, points[-1][1], z)); times.append(times[-1] + swing)
    points.append((out_x, 0.0, z)); times.append(times[-1] + lower)
    total = times[-1]
    launch = list(zip(times, points))
    recover = [(total - t, p) for t, p in reversed(launch)]
    return name, launch, recover

def side(x, out): return -out if x < 0 else out

def newport_like():
    # The davit arms are part of the hull model and cannot move with the boats, so the boats pass through them as they swing out.
    # Boat 3 sits below boat 2; the upper one leaves first (it is last in the list) and boat 3 rises to its place.
    return [boat("BD_LCVP_1", (-0.11978, 0.17960, -0.04568), -0.192),
            boat("BD_LCVP_3", (0.12202, 0.13288, -0.18302), 0.192, lift_y=0.17410),
            boat("BD_LCVP_2", (0.12202, 0.17410, -0.18302), 0.192)]

SHIPS = {
    # ship: folder, overlay file, which boat, animation files the ship has already, its places in order
    "usn_lst_newport": (boatdeck, "usn_lst_newport.ini", 1, 0, newport_like()),
    "rn_lpd_fearless": (boatdeck, "rn_lpd_fearless.ini", 1, 0,
                        [boat("BD_LCVP_%d" % (i + 1), p, side(p[0], 0.212)) for i, p in enumerate([
                            (-0.15103, 0.18987, 0.00372), (0.15103, 0.18987, 0.00372), (-0.14285, 0.19820, 0.33703), (0.14285, 0.19820, 0.33703)])]),
    "plan_lst_yukan": (boatdeck, "plan_lst_yukan.ini", 1, 0,
                       [boat("BD_LCVP_1", (-0.07291, 0.13571, -0.42854), -0.146), boat("BD_LCVP_2", (0.07291, 0.13571, -0.42854), 0.146)]),
    # The crane lifts each boat over the deck edge, where catwalks reach out to 0.205: two go to port, the aft one to starboard.
    "usn_lpd_austin": (boatdeck, "usn_lpd_austin.ini", 2, 0,
                       [boat("BD_LCVP_1", (-0.07485, 0.22186, 0.04449), -0.240, 0.30, lift=30, swing=60, lower=60),
                        boat("BD_LCVP_2", (0.0, 0.22186, 0.04449), -0.240, 0.30, lift=30, swing=60, lower=60),
                        boat("BD_LCVP_3", (0.11145, 0.17172, -0.13541), 0.240, 0.30, lift=30, swing=60, lower=60)]),
    "ae_lst_hernan_cortes": (more, "ae_lst_hernan_cortes.ini", 1, 1, newport_like()),
    "rn_lph_ocean": (more, "rn_lph_ocean.ini", 1, 1,
                     [boat("BD_LCVP_%d" % (i + 1), p, side(p[0], 0.254)) for i, p in enumerate([
                         (-0.19195, 0.14240, -0.00149), (0.19195, 0.14240, -0.00149), (-0.19195, 0.14240, -0.47021), (0.19195, 0.14240, -0.47021)])]),
    # Davit boats only: the dock craft are cargo-slot models that the game may flip at random, so they get no animation.
    "ae_lsd_galicia": (more, "ae_lsd_galicia.ini", 2, 0,
                       [None, None, None,
                        boat("BD_LCVP_1", (-0.12946, 0.12127, -0.29314), -0.268),
                        boat("BD_LCVP_2", (0.12946, 0.12127, -0.29314), 0.268)]),
}
KEEP_PARTS = {"ae_lsd_galicia": "CargoSlot3,CargoSlot4,CargoSlot5,BD_LCVP_1,BD_LCVP_2"}
def v(p): return "%.5f,%.5f,%.5f" % p

for ship, (folder, overlay, boat, existing, parts) in SHIPS.items():
    file = "boatdeck_" + ship
    names = []
    out = ["# Boat Deck: davits and cranes of %s. Each animation moves one stowed boat." % ship,
           "# Launch_<part> takes it into the water, where Boat Deck puts the real boat; Recover_<part> lifts it back.", "",
           "[Animations]", "NumberOfAnimations=%d" % (2 * len(parts))]
    places = parts
    parts = [p for p in parts if p]
    for part, _, _ in parts: names += ["Launch_" + part, "Recover_" + part]
    out += ["Animation%d=%s" % (i + 1, n) for i, n in enumerate(names)] + [""]
    body = []
    for part, launch, recover in parts:
        for kind, steps in (("Launch", launch), ("Recover", recover)):
            key = kind + "_" + part
            out += ["[%s]" % key, "NumberOfSequencesToPlay=1", "Sequence1=%s_Steps" % key, "Sequence1_Model=" + part, ""]
            body += ["[%s_Steps]" % key, "NumberOfSteps=%d" % len(steps)]
            for i, (t, p) in enumerate(steps, 1):
                body += ["Time%d=%g" % (i, t), "Position%d=%s" % (i, v(p)), "Smoothness%d=EaseInOut" % i]
            body.append("")
    os.makedirs(os.path.join(folder, "animations"), exist_ok=True)
    with open(os.path.join(folder, "animations", file + ".ini"), "w", encoding="utf-8", newline="\r\n") as f:
        f.write("\n".join(out + body))

    # the keys in the overlay
    path = os.path.join(folder, "vessels_overwrite", overlay)
    text = open(path, encoding="utf-8").read().replace("\r\n", "\n")
    text = re.sub(r"\nBoat\d_(Launch|Recovery)Animations=[^\n]*", "", text)
    text = re.sub(r"\n\[Animations\]\n(?:[^\[\n][^\n]*\n|\n)*?(?=\[|\Z)", "\n", text)
    parts_key = "Boat%d_Parts=" % boat
    line = re.search(r"\n%s[^\n]*" % re.escape(parts_key), text)
    assert line, (ship, parts_key)
    order = KEEP_PARTS.get(ship) or ",".join(p for p, _, _ in parts)
    text = text[:line.start()] + "\n" + parts_key + order + text[line.end():]   # the order of the places
    line = re.search(r"\n%s[^\n]*" % re.escape(parts_key), text)
    launch_list = ",".join("Launch_" + p[0] if p else "" for p in places)     # empty entries: places without an animation
    recover_list = ",".join("Recover_" + p[0] if p else "" for p in places)
    text = text[:line.end()] + "\nBoat%d_LaunchAnimations=%s\nBoat%d_RecoveryAnimations=%s" % (boat, launch_list, boat, recover_list) + text[line.end():]
    # Boat Deck loads the file itself, on top of the ship's own [Animations]: nothing of the ship's needs repeating
    text = re.sub(r"\nAnimationFiles=[^\n]*", "", text)
    line = re.search(r"\n\[DefaultBoatDeck\][^\n]*", text)
    text = text[:line.end()] + "\nAnimationFiles=" + file + text[line.end():]
    with open(path, "w", encoding="utf-8", newline="\r\n") as f:
        f.write(text)
    print(ship, len(parts), "parts,", 2 * len(parts), "animations ->", file)
