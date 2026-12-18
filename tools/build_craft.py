"""Landing craft of the Boat Deck mod: ship files, cargo, names; optional pictures of every load.
py -I build_craft.py <libs> <mod folder> <work folder with rn_lcvp.obj, usn_lcvp.obj, meshes.pkl, veh.pkl> [pics]"""
import sys; sys.path[:0] = sys.argv[1].split(";")
import os, shutil, math, pickle
import numpy as np
MOD, WORK = sys.argv[2], sys.argv[3]
K = .01488
def v3(*a): return ",".join("%.5f" % (x * K) for x in a)
def write(rel, text):
    p = os.path.join(MOD, *rel.split("/")); os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, "w", encoding="utf-8", newline="\r\n").write(text.strip() + "\n")
def sec(name, **kv): return "[%s]\n" % name + "\n".join("%s=%s" % x for x in kv.items()) + "\n"

# ------------------------------------------------------------------ cargo: the game's own models, by reference
def part(mf, root, mesh, tf, mat): return dict(ResourcesMeshFolder=mf, RootMesh=root, Mesh=mesh, ResourcesMaterialFolder=tf, Material=mat, HideWithActiveDamageModel="False", ModuleType="MilitaryVehicles")
G = "ground objects/"
PARTS = {
 "cargo_bd_m60_hull": part(G+"usa_m60/", "usa_m60", "usa_m60_hull", G+"usa_m60/", "usa_m60_mat"),
 "cargo_bd_m60_turret": part(G+"usa_m60/", "usa_m60", "usa_m60_turret", G+"usa_m60/", "usa_m60_mat"),
 "cargo_bd_m60_barrel": part(G+"usa_m60/", "usa_m60", "usa_m60_barrel", G+"usa_m60/", "usa_m60_mat"),
 "cargo_bd_m113_hull": part(G+"usa_m113/", "usa_m113", "usa_m113_chassis", G+"usa_m113/", "usa_m113_mat"),
 "cargo_bd_m113_cupola": part(G+"usa_m113/", "usa_m113", "usa_m113_turret", G+"usa_m113/", "usa_m113_mat"),
 "cargo_bd_hmmwv": part(G+"usa_hmmwv/", "usa_hmmwv_hd", "usa_hmmwv", G+"usa_hmmwv/", "usa_hmmwv_hd_mat"),
 "cargo_bd_hmmwv_roof": part(G+"usa_hmmwv/", "usa_hmmwv_hd", "usa_hmmwv_turret_base", "ships/materials/", "usn_parts"),
}
# stock cargo that is used as it is (only for the pictures)
MP = ("ships/_modular_parts/", "usn_cargo_modular_parts"); AR = ("ships/assault_raft/", "assault_raft")
STOCK = {"cargo_usn_2x1_5": MP+("usn_cargo_2x1_5", "ships/materials/", "usn_cargoatlas"), "cargo_usn_2x1_3": MP+("usn_cargo_2x1_3", G+"usa_m109a2/", "usa_m109a2_mat"),
         "cargo_usn_2x1_8": MP+("usn_cargo_2x1_8", "ships/materials/", "usn_cargoatlas"), "cargo_usn_seals": AR+("assault_raft_crew_us", "", "usn_seals_mat"), "cargo_rn_sbs": AR+("assault_raft_crew_rn", "", "rn_sbs_mat"),
         "cargo_usn_car-15": AR+("assault_raft_rifles_us", "", "usn_seals_mat"), "cargo_rn_slr": AR+("assault_raft_rifles_rn", "", "rn_sbs_mat")}
U = 1 / K                                                              # offsets inside a vehicle are given in game units
def Eu(a):
    x, y, z = np.radians(a); c, s = np.cos, np.sin
    return np.array([[c(y),0,s(y)],[0,1,0],[-s(y),0,c(y)]]) @ np.array([[1,0,0],[0,c(x),-s(x)],[0,s(x),c(x)]]) @ np.array([[c(z),-s(z),0],[s(z),c(z),0],[0,0,1]])
def m60(): return [("cargo_bd_m60_hull", (0,0,0)), ("cargo_bd_m60_turret", (0,.0252*U,.009*U)), ("cargo_bd_m60_barrel", (0,(.0252+.0055)*U,(.009+.0185)*U))]
def m113(): return [("cargo_bd_m113_hull", (0,0,0)), ("cargo_bd_m113_cupola", (0,.0265*U,-.0023*U))]
def hmmwv(): return [("cargo_bd_hmmwv", (0,0,0)), ("cargo_bd_hmmwv_roof", (0,0,0))]
def troops(uk=False): return [("cargo_rn_sbs" if uk else "cargo_usn_seals", (0,.2,0)), ("cargo_rn_slr" if uk else "cargo_usn_car-15", (0,.2,0))]
one = lambda n, dx=0, dy=0, dz=0: [(n, (dx,dy,dz))]

# ------------------------------------------------------------------ the craft (metres; y 0 is the waterline, +z the bow)
# a load is a list of (parts, x, z, yaw); 'floor' gives the height of the well floor, 'pitch' its slope
CRAFT = {
 "usn_lc_lcm8": dict(
   name="LCM-8", typ="LCM,Landing Craft", text="The LCM-8 (\"Mike boat\") carries one main battle tank, vehicles, up to 54 tonnes of cargo or 200 troops from amphibious ships to the beach. Used by the US Navy and Army and many allied navies.",
   L=22.3, B=6.4, H=3.1, disp=105, kn=12, back=4, hp=1300, rudder=4.5, rforce=1.1, shafts=2, accel=1.5,
   folder="ships/usn_lcm8/", root="usn_lcm8", mesh="usn_lcm8", mat="usn_lcm8_mat", radar=True, bridge=(0, 3.2, -7.2), capacity=200, vis=6, noise=150, cost=40, dmg=None,
   nations=("US", "Australia", "Spain", "South_Vietnam"), floor=lambda z: .62-.0485*(z+3), pitch=2.77,
   loads=[("Tank", [(m60(), 0, 1.1, 0)]), ("APC", [(m113(), 0, 6.0, 0), (m113(), 0, .3, 0)]), ("Artillery", [(one("cargo_usn_2x1_3"), 0, 2.4, 180)]),
          ("Vehicles", [(one("cargo_usn_2x1_5"), 0, .1, 0)]), ("Supplies", [(one("cargo_usn_2x1_8"), 0, 1.6, 0)]),
          ("Troops", [(troops(), -.95, 5.6, 0), (troops(), .95, 4.9, 0), (troops(), -.95, 1.2, 0), (troops(), .95, .6, 0), (troops(), 0, -2.3, 0)])]),
 "usn_lc_lcvp": dict(
   name="LCVP", typ="LCVP,Landing Craft", text="The Landing Craft, Vehicle, Personnel carries 36 troops or one light vehicle. Amphibious ships carry it on deck or in davits.",
   L=11.0, B=3.3, H=1.9, disp=12, kn=12, back=4, hp=225, rudder=9, rforce=1.7, shafts=1, accel=2.2,
   folder="assets/models/vessels/boatdeck/", root="usn_lcvp.obj", mesh="usn_lcvp", matfolder="ships/usn_lcm8/", mat="usn_lcm8_mat", radar=False, bridge=(-.7, 1.5, -3.4), capacity=36, vis=4, noise=145, cost=15,
   nations=("US", "Spain", "China", "RoC", "Brazil", "Chile"), floor=lambda z: .03, pitch=0,
   loads=[("Troops", [(troops(), 0, 3.2, 0), (troops(), 0, -.2, 180)]), ("Vehicles", [(hmmwv(), 0, 1.75, 0)])]),
 "rn_lc_lcvp": dict(
   name="LCVP (Royal Navy)", typ="LCVP,Landing Craft", text="Landing Craft, Vehicle, Personnel of the Royal Marines, with a cover for up to 35 troops. Carried in davits by the Fearless class.",
   L=12.0, B=3.2, H=2.2, disp=16, kn=15, back=4, hp=440, rudder=9, rforce=1.8, shafts=2, accel=2.2,
   folder="assets/models/vessels/boatdeck/", root="rn_lcvp.obj", mesh="rn_lcvp", matfolder="ships/rn_lcvp/", mat="rn_lcvp_mat", radar=True, bridge=(0, 2.4, -4.2), capacity=35, vis=4.5, noise=145, cost=15,
   nations=("UK",), floor=lambda z: .18, pitch=0,
   loads=[("Troops", [(troops(True), 0, 3.9, 0), (troops(True), 0, .2, 0)])]),
}
SWAP = {"UK": {"cargo_usn_seals": "cargo_rn_sbs", "cargo_usn_car-15": "cargo_rn_slr"}, "China": {"cargo_usn_seals": "cargo_wp_spetsnaz", "cargo_usn_car-15": "cargo_wp_aks-74"}}
def slots(c):
    """every part of every load gets a slot of its own"""
    S, per = [], {}
    for n, L in c["loads"]:
        for parts, x, z, yaw in L:
            R = Eu((c["pitch"] if not yaw else -c["pitch"], yaw, 0)); P = np.array((x, c["floor"](z)+.02, z))
            for cargo, off in parts:
                S.append((P + R @ np.array(off, float), (c["pitch"] if not yaw else -c["pitch"], yaw, 0))); per.setdefault(n, []).append((len(S), cargo))
    return S, per

def vessel(fn, c):
    L, B, H = c["L"], c["B"], c["H"]; g = L * K; o = [sec("General", UnitType="Vessel", DefaultCameraDistance="%.2f" % max(.5, g*2.4), MinCameraDistanceForeAft="%.2f" % (g*.75), MinCameraDistanceBroadside="%.2f" % (g*.75), CameraPivotHeight="0.03",
        Length=L, Beam=B, CompartmentsHeight="%.3f" % (H*K*.8), ArmorType="None", NumberOfDCTeams=0)]
    A = lambda **k: o.append(k)
    o.append(sec("OpticalView", Views="binocular_7x50,binocular_10x50", DefaultView="binocular_7x50"))
    o.append(sec("Physics", Displacement=c["disp"], MaxForwardVelocity=c["kn"], MaxBackwardVelocity=c["back"], LinearDrag=.92, MaxAccelerationFactor=c["accel"], MinAccelerationFactor=.1, RudderTurnRate=c["rudder"], RudderForce=c["rforce"],
        TiltFactor=.15, PitchFactor=0, TrimDepth=0, TrimAngle=0, CenterToKeelDist=0, TransportCapacity=c["capacity"]))
    o.append(sec("Buoyancy", Density=.5, OutOfWaterDrag=25, SubmergedDrag=25))
    o.append(sec("SensorData", VisualIdentificationRange=c["vis"], IRSignature="Small", RCS="Small" if L > 15 else "VerySmall", BaseNoise=c["noise"], FlowNoise=1, CavitationNoise=8, BladesCount=4, MinNoiseClassificationTreshold=5, ElectricFrequency=60))
    o.append(sec("AI", UnitCostValue=c["cost"], UnitScoreValue=1, MissilesToSaturate=1, TorpedoesToSaturate=1, HasChaff="False", Role="Landing"))
    o.append(sec("ControlSystem", ModuleType="CIC", Collider="coll_bridge")); o.append(sec("MainPowerSystem", Type="Diesel", HorsePower=c["hp"], Collider="coll_engineroom"))
    n = c["shafts"]; o.append(sec("PropulsionSystems", NumberOfPropulsionSystems=n))
    for i in range(n): o.append(sec("PropulsionSystem%d" % (i+1), Mount="Dummy", RotationDirection=("Left", "Right")[i]))
    o.append(sec("RudderSystems", NumberOfRudderSystems=1)); o.append(sec("RudderSystem1", Mount="Dummy"))
    x, y, z = c["bridge"]; o.append(sec("SensorSystems", NumberOfSensorSystems=2 if c["radar"] else 1))
    o.append(sec("SensorSystem1", Type="Visual", SystemName="Optics", Mount="Dummy", MountPosition=v3(x, y+.4, z)))
    if c["radar"]: o.append(sec("SensorSystem2", Type="Radar", SystemName="Nav_Radar", Mount="Dummy", MountPosition=v3(x, y+1.6, z), Collider="coll_bridge"))
    # cargo
    S, per = slots(c); names = [n for n, _ in c["loads"]]
    o.append("# Each vehicle, or part of one, has a slot of its own; a loadout uses some of them.")
    o.append("[Cargo]\nAvailableLoadouts=%s\nNumberOfCargoSlots=%d\n" % (",".join(names), len(S)) + "\n".join("Slot%d=%s|%s" % (i+1, v3(*p), ",".join("%g" % a for a in r)) for i, (p, r) in enumerate(S)) + "\n")
    def load(sn, lst, n, sw={}): o.append("[%s]\nHoldType=MilitaryCargo\n" % sn + ("TransportCapacity=%d\n" % c["capacity"] if n == "Troops" else "") + "\n".join("Slot%d=%s" % (i, sw.get(q, q)) for i, q in lst) + "\n")
    load("Cargo_Default", per[names[0]], names[0])
    if names[0] == "Troops" and "UK" not in c["nations"]:
        for na, sw in SWAP.items(): load("Cargo_Default_"+na, per["Troops"], "Troops", sw)
    for n in names:
        load("Cargo_"+n, per[n], n)
        if n == "Troops" and "UK" not in c["nations"]:
            for na, sw in SWAP.items(): load("Cargo_Troops_"+na, per[n], n, sw)
    o.append("[Cargo_Empty]\nHoldType=MilitaryCargo\n")
    m = dict(ResourcesFolder=c["folder"], ResourcesRoot=c["root"], ResourcesMesh=c["mesh"]);
    if c.get("matfolder"): m["ResourcesMaterialFolder"] = c["matfolder"]
    m["ResourcesMaterial"] = c["mat"]; o.append(sec("Models", **m))
    s = "Small" if L > 15 else "Small"; st = -g/2
    o.append(sec("Particles", SmallFireEffectClass="SmallShipFire_Small", SmallFireEffectPosition="0,0,0", ModerateFireEffectClass="ModerateShipFire_Small", ModerateFireEffectPosition="0,0,0", SevereFireEffectClass="SevereShipFire_Small", SevereFireEffectPosition="0,0,0",
        SecondaryExplosionEffectClass="SecondaryExplosions", SecondaryExplosionEffectPosition="0,0,0", KillExplosionEffect="effects/explosions/emitters/missile_hit_ship_3", KillExplosionEffectPosition="0,0.05,-0.05", OilSlickEffect="effects/damage/emitters/OilSlick_Medium", OilSlickEffectPosition="0,0,0",
        SinkingBubblesEffect="effects/ships/emitters/sinkingbubbles_ship", SinkingBubblesEffectPosition="0,0,0", DistressFlareEffect="None", BowWave="ships/particles/bowwave_small" if L > 15 else "True", PropWash="ships/particles/propwash_small" if L > 15 else "True", Cavitation="False",
        BowWavePosition="0,0,%.3f" % (g*.42), PropWashPosition="0,-0.01,%.3f" % st))
    q = L / 31; o.append(sec("Foam", SternFoamTexture="ships/particles/wake/Ceto_Propwash", SternFoamPosition="0,0,%.3f" % (st*.75), SternFoamDuration=int(15+20*q), SternFoamSize="%.2f" % max(.1, .25*q), SternFoamSpacing="%.2f" % max(.05, .15*q), SternFoamExpansion=.025, SternFoamMomentum=.01, SternFoamSpin=0, SternFoamAlpha=2, SternFoamJitter=.25,
        OverlayHeightTexture="ships/particles/wake/bowwave_hm", OverlayHeightMaskTexture="ships/particles/wake/bowwave_hm", OverlayHeightMaxAlpha=0.0, OverlayNormalTexture="ships/particles/wake/bowwave_normal", OverlayNormalMaskTexture="ships/particles/wake/bowwave_normal", OverlayNormalMaxAlpha=10,
        OverlayFoamTexture="ships/particles/wake/bowwave_tx2", OverlayFoamMaskTexture="ships/particles/wake/bowwave_mask", OverlayFoamMaxAlpha=1, KelvinWaves="%.2f,%.2f" % (max(.5, 1.2*q), max(.34, .8*q)), VelocityForMaxParticles=c["kn"]))
    a = []
    for p, clip, pr, v in (("Engine", "Ship-Turbine-Small", "0.4,0.9", .8), ("Prop", "Ship-Propeller", "0.1,0.6", .8), ("Flow", "Ship-Flow", None, .8)):
        a += [p+"AudioClip=audio/ships/"+clip, p+"AudioPosition=0,0,0", p+"AudioRollOff=Logarithmic", p+"AudioDistance=1,20", p+("AudioPitchRange="+pr if pr else "AudioPitch=1"), p+"AudioVolume=%g" % v]
    o.append("[Sounds]\nSoundMode=1\n" + "\n".join(a) + "\n")
    col = {"coll_bridge": ((x, y, z), (1.6, 1.8, 1.6)), "coll_engineroom": ((0, .2, -L*.32), (B*.6, 1.2, L*.22)), "coll_hull": ((0, H*.18, 0), (B*.95, H, L*.96))}
    o.append("[Colliders]\nUseKinematicCollision=True\nNumberOfMeshColliders=0\nNumberOfColliders=3\n" + "\n".join("Collider%d=%s" % (i+1, k) for i, k in enumerate(col)) + "\n")
    for k, (p, sc) in col.items(): o.append(sec(k, Collider="Box", Position=v3(*p), Rotation="0,0,0", Scale=v3(*sc)))
    write("vessels/%s.ini" % fn, "\n".join(o))
    N = list(c["nations"]); v = [sec("General", HullnumberReference="", EmblemReference="", NationFlagReference="", AllVariantsAreOfSameNation="False", GenericVariants="True", NumberOfVariants=len(N))]
    for i, x in enumerate([N[0]] + N): v.append(sec("Default" if i == 0 else "Variant%d" % i, ResourcesHullnumberFolder="textures/Misc/", HullnumberTexture="transparent", ResourcesFlagFolder="ships/materials/textures/", FlagTexture="none", Nation=x))
    write("vessels/%s_variants.ini" % fn, "\n".join(v)); return N

names = []
for fn, c in CRAFT.items():
    N = vessel(fn, c); names.append("[%s]\nType=%s\nDefault=%s,%s\nDefaultDescription=%s\n" % (fn, c["typ"], c["name"], c["name"], c["text"]) + "\n".join("Variant%d=%s,%s" % (i+1, c["name"], c["name"]) for i in range(len(N))) + "\n")
write("language_en/vessel_names.ini", "\n".join(names))
write("language_en/loadout_names.ini", "[LoadoutNames]\nTank=Main battle tank\nAPC=Armoured personnel carriers\nArtillery=Self-propelled howitzer\nSupplies=Supplies\n")
write("systems/cargo.ini", "# Vehicles for the landing craft. All models are the game's own.\n" + "\n".join(sec(k, **v) for k, v in PARTS.items()))
d = os.path.join(MOD, "assets", "models", "vessels", "boatdeck"); os.makedirs(d, exist_ok=True)
for f in ("usn_lcvp.obj", "rn_lcvp.obj"): shutil.copy(os.path.join(WORK, f), d)
print("craft written:", ", ".join(CRAFT))

if "pics" in sys.argv:
    sys.argv = ["x", sys.argv[1], WORK]
    from lc_view import *
    import lc_view
    veh = pickle.load(open(WORK+"/veh.pkl", "rb")); tex = {}
    for u in veh.values():
        for nm, me, mf, ro, tf, ma, v, t, uv, tx, R, T in u: tex[ma.lower()] = tx
    for k in ("usn_cargoatlas", "usn_seals_mat", "rn_sbs_mat", "rn_lcvp_mat", "usn_lcm8_mat"): tex[k] = WORK+"/"+k+".png"
    RAW = {}                                                           # vehicle parts without their place in the vehicle
    for u in veh.values():
        for nm, me, mf, ro, tf, ma, v, t, uv, tx, R, T in u: RAW[me] = ((v-T)@R, t, uv)
    def obj(f):
        V, VT, F = [], [], []
        for l in open(f):
            q = l.split()
            if l.startswith("v "): V.append([float(x) for x in q[1:]])
            elif l.startswith("vt "): VT.append([float(x) for x in q[1:]])
        V = np.array(V); return V, np.arange(len(V)).reshape(-1, 3), np.array(VT)
    for f in ("usn_lcvp", "rn_lcvp"): RAW[f] = obj(WORK+"/"+f+".obj")
    RAW["usn_lcm8"] = M["ships/usn_lcm8/usn_lcm8"]["usn_lcm8"]
    lc_view.M["q"] = {}
    for r in ("ships/_modular_parts/usn_cargo_modular_parts", "ships/assault_raft/assault_raft"): RAW.update(M[r])
    lc_view.M["q"] = RAW
    def it(mesh, mat, rot=(0,0,0), pos=(0,0,0)): i = item("q", mesh, None, rot, pos); i[4][0] = tex.get(mat.lower()); return i
    for fn, c in CRAFT.items():
        S, per = slots(c); fr = []
        for n, lst in per.items():
            sc = [it(c["mesh"], c["mat"])]
            for i, cargo in lst:
                p = PARTS.get(cargo); me, ma = (p["Mesh"], p["Material"]) if p else (STOCK[cargo][2], STOCK[cargo][4])
                sc.append(it(me, ma, S[i-1][1], S[i-1][0]*K))
            for k, e in enumerate(((1.2, .9, .8), (.25, 1.4, -.1), (1.2, .12, .0))): f = WORK+"/c.png"; pic(sc, f, e); im = Image.open(f).convert("RGB"); ImageDraw.Draw(im).text((8, 8), fn+" "+n, fill=(255, 255, 0)); fr.append(im)
        Z = Image.new("RGB", (2700, 560*len(per)))
        for i, im in enumerate(fr): Z.paste(im, (i % 3*900, i//3*560))
        Z.resize((1500, Z.height*1500//2700)).save(WORK+"/load_%s.png" % fn)






