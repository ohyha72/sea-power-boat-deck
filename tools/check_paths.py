# Moves each stowed boat (leaving out what it already touches when stowed: davits, cradles) along its animation and counts hull points inside the boat's box (shrunk by 10 %).
import sys, re, glob, os, pickle, numpy as np
M = pickle.load(open(sys.argv[1], 'rb')); stage = sys.argv[2]; ocean = sys.argv[3]
def obj(p):
    V=[];G={};c=None
    for l in open(p,encoding='utf-8',errors='replace'):
        if l.startswith('v '): V.append([float(x) for x in l.split()[1:4]])
        elif l[:2] in('o ','g '): c=l[2:].strip();G.setdefault(c,[])
        elif l.startswith('f ') and c is not None: G[c].append([abs(int(x.split('/')[0]))-1 for x in l.split()[1:]])
    return np.array(V),G
box = {'usn': (np.array([-0.0253,-0.0112,-0.0836]), np.array([0.0253,0.0327,0.0856])), 'rn': (np.array([-0.0235,-0.0092,-0.0856]), np.array([0.0235,0.0696,0.0955]))}
def hull_of(ship):
    if ship == 'rn_lph_ocean':
        V,G = obj(ocean); keep=[n for n in G if not re.search('boat|rhib|davit|crane|flag|radar|light|trans', n, re.I)]
        return V[np.unique([i for n in keep for f in G[n] for i in f])]
    s = 'usn_lst_newport' if ship == 'ae_lst_hernan_cortes' else ship
    r = 'ships/%s/%s' % (s, s)
    keep = [k for k in M[r] if not re.search('coll|lod|cavitation|dummies|boats|lcvp|flag|crew', k)]
    return np.concatenate([M[r][k][0] for k in keep])
bad = 0
for p in sorted(glob.glob(stage + '/*/animations/boatdeck_*.ini')):
    ship = os.path.basename(p)[9:-4]; H = hull_of(ship); kind = 'rn' if ship.startswith('rn_') else 'usn'
    lo, hi = box[kind]; lo, hi = lo * 0.9, hi * 0.9
    secs = {}; cur = None
    for l in open(p, encoding='utf-8'):
        l = l.strip(); m = re.match(r'\[(.+)\]', l)
        if m: cur = secs.setdefault(m[1], {})
        elif '=' in l and cur is not None: k, v = l.split('=', 1); cur[k] = v
    for name, s in secs.items():
        if not name.endswith('_Steps'): continue
        steps = [np.array([float(x) for x in s['Position%d' % i].split(',')]) for i in range(1, int(s['NumberOfSteps']) + 1)]
        rest = steps[0] if name.startswith('Launch') else steps[-1]
        cradle = np.all((H > rest + lo) & (H < rest + hi), axis=1)     # what the boat sits in when stowed
        Hp = H[~cradle]; worst = 0; where = None
        for a, b in zip(steps, steps[1:]):
            for t in np.linspace(0, 1, 25):
                c = a + (b - a) * t
                if c[1] < 0.012: continue      # in the water: the hull below the waterline is not a problem here
                inside = np.all((Hp > c + lo) & (Hp < c + hi), axis=1).sum()
                if inside > worst: worst, where = inside, c.round(3)
        if worst: bad += 1
        print('%-22s %-26s %s' % (ship, name, 'clear' if not worst else '%d hull points at %s' % (worst, where)))
print('PATHS CLEAR' if not bad else '%d paths touch the hull' % bad)
