"""Original model of one Royal Navy LCVP. It is painted with the game's own texture ships/rn_lcvp/rn_lcvp_mat, which is only referenced.
py -I rn_lcvp.py <libs> <out obj> [<work folder for pictures>]      metres: +z bow, +y up, y 0 = waterline; written in model units."""
import sys;sys.path[:0]=sys.argv[1].split(";")
import numpy as np,math
M=.01488;DR=.62;T=[];UV=[]
def tri(p,u):
    p=np.array(p,float)
    if np.linalg.norm(np.cross(p[1]-p[0],p[2]-p[0]))<1e-7: return
    T.append(p);UV.append(u)
def quad(p,u,out):
    """4 corners, uv per corner; turned so that it faces 'out'"""
    p=[np.array(q,float) for q in p];n=np.cross(p[2]-p[0],p[3]-p[1])
    if np.dot(n,out)<0: p,u=p[::-1],u[::-1]
    tri([p[0],p[1],p[2]],[u[0],u[1],u[2]]);tri([p[0],p[2],p[3]],[u[0],u[2],u[3]])
def U(z): return .042+(6.1-z)/11.85*.938
deck=lambda x,z:(U(z),.62+x*.083)
dark=(.56,.46);grey=(.95,.60);green=(.93,.79)
def box(x0,x1,y0,y1,z0,z1,uv=grey,top=None,bottom=False):
    c=lambda a,b,d:(a,b,d);f=[([c(x0,y0,z0),c(x0,y0,z1),c(x0,y1,z1),c(x0,y1,z0)],(-1,0,0)),([c(x1,y0,z0),c(x1,y0,z1),c(x1,y1,z1),c(x1,y1,z0)],(1,0,0)),([c(x0,y0,z0),c(x1,y0,z0),c(x1,y1,z0),c(x0,y1,z0)],(0,0,-1)),([c(x0,y0,z1),c(x1,y0,z1),c(x1,y1,z1),c(x0,y1,z1)],(0,0,1)),([c(x0,y1,z0),c(x1,y1,z0),c(x1,y1,z1),c(x0,y1,z1)],(0,1,0))]
    if bottom: f.append(([c(x0,y0,z0),c(x1,y0,z0),c(x1,y0,z1),c(x0,y0,z1)],(0,-1,0)))
    for p,n in f: quad(p,[uv]*4,n)
def cyl(x,z,y0,y1,r,n=10,uv=grey):
    a=np.linspace(0,2*math.pi,n+1)
    for i in range(n):
        p=lambda k,y:(x+r*math.cos(a[k]),y,z+r*math.sin(a[k]));quad([p(i,y0),p(i+1,y0),p(i+1,y1),p(i,y1)],[uv]*4,(math.cos(a[i]+.3),0,math.sin(a[i]+.3)))
        tri([(x,y1,z),p(i+1,y1),p(i,y1)],[uv]*3)
#      z    deck half width, deck height, chine half width, chine height, keel height (above the keel line)
ST=[(-5.75,1.20,1.60,1.12,.62,.30),(-4.4,1.38,1.60,1.26,.46,.10),(-3.0,1.48,1.60,1.34,.38,.0),(-1.5,1.52,1.62,1.36,.36,.0),(0.,1.53,1.65,1.36,.37,.0),(1.5,1.52,1.69,1.33,.40,.08),(3.0,1.47,1.76,1.25,.50,.22),(4.2,1.37,1.84,1.14,.66,.42),(5.1,1.27,1.92,1.03,.84,.64),(5.8,1.18,2.00,.96,1.02,.86)]
W=1.0;FL=.80;ZA,ZF=-3.1,5.8                                         # troop well: half width, floor, aft end, bow end
def well(z): return W if z<4.5 else W-(z-4.5)*.07
for a,b in zip(ST,ST[1:]):
    for s in(1,-1):
        P=lambda q,k:{'d':(s*q[1],q[2],q[0]),'c':(s*q[3],q[4],q[0]),'k':(0,q[5],q[0])}[k];sv=lambda q,y:(U(q[0]),.748+(q[2]-y)*.062)
        quad([P(a,'d'),P(b,'d'),P(b,'c'),P(a,'c')],[sv(a,a[2]),sv(b,b[2]),sv(b,b[4]),sv(a,a[4])],(s,-.1,0))
        quad([P(a,'c'),P(b,'c'),P(b,'k'),P(a,'k')],[(U(a[0]),.91),(U(b[0]),.91),(U(b[0]),.97),(U(a[0]),.97)],(s*.3,-1,0))
        rail=.07                                                      # rubbing strake
        for q0,q1,n in((0,rail,(s,0,0)),): quad([(s*(a[1]+.05),a[2]-.16,a[0]),(s*(b[1]+.05),b[2]-.16,b[0]),(s*(b[1]+.05),b[2]-.04,b[0]),(s*(a[1]+.05),a[2]-.04,a[0])],[green]*4,n);quad([(s*(a[1]+.05),a[2]-.04,a[0]),(s*(b[1]+.05),b[2]-.04,b[0]),(s*b[1],b[2]-.04,b[0]),(s*a[1],a[2]-.04,a[0])],[green]*4,(0,1,0))
# deck, side decks, well
cuts=sorted({q[0] for q in ST}|{ZA,4.5});f=lambda z,i:float(np.interp(z,[q[0] for q in ST],[q[i] for q in ST]))
for z0,z1 in zip(cuts,cuts[1:]):
    d0,d1,h0,h1=f(z0,1),f(z1,1),f(z0,2),f(z1,2)
    if z1<=ZA+1e-6: quad([(-d0,h0,z0),(d0,h0,z0),(d1,h1,z1),(-d1,h1,z1)],[(.87+(-3.1-z)*.037,.62+x*.083) for x,z in((-d0,z0),(d0,z0),(d1,z1),(-d1,z1))],(0,1,0));continue
    w0,w1=well(z0),well(z1)
    for s in(1,-1):
        quad([(s*d0,h0,z0),(s*w0,h0,z0),(s*w1,h1,z1),(s*d1,h1,z1)],[deck(s*d0,z0),deck(s*1.16,z0),deck(s*1.16,z1),deck(s*d1,z1)],(0,1,0))
        quad([(s*w0,h0,z0),(s*w0,FL,z0),(s*w1,FL+.0,z1),(s*w1,h1,z1)],[(U(z0),.495),(U(z0),.435),(U(z1),.435),(U(z1),.495)],(-s,0,0))
    quad([(-w0,FL,z0),(w0,FL,z0),(w1,FL,z1),(-w1,FL,z1)],[deck(-w0,z0),deck(w0,z0),deck(w1,z1),deck(-w1,z1)],(0,1,0))
quad([(-W,FL,ZA),(W,FL,ZA),(W,1.6,ZA),(-W,1.6,ZA)],[dark]*4,(0,0,1))
q=ST[0];quad([(-q[1],q[2],q[0]),(q[1],q[2],q[0]),(q[3],q[4],q[0]),(-q[3],q[4],q[0])],[(.93,.75),(.97,.75),(.97,.82),(.93,.82)],(0,0,-1));tri([(q[3],q[4],q[0]),(-q[3],q[4],q[0]),(0,q[5],q[0])],[(.93,.91),(.97,.91),(.95,.97)])
# bow plate below the ramp, and the raised ramp
q=ST[-1];quad([(-q[3],q[4],q[0]),(q[3],q[4],q[0]),(.93,FL,q[0]),(-.93,FL,q[0])],[green]*4,(0,-.2,1));tri([(-q[3],q[4],q[0]),(0,q[5],q[0]),(q[3],q[4],q[0])],[(.05,.83)]*3)
r=[(5.82,FL+.02),(6.42,2.58)];w=1.06
quad([(-.95,r[0][1],r[0][0]),(.95,r[0][1],r[0][0]),(w,r[1][1],r[1][0]),(-w,r[1][1],r[1][0])],[(.155,.42),(.33,.42),(.33,.245),(.155,.245)],(0,-.3,1))
quad([(-.95,r[0][1],r[0][0]-.07),(.95,r[0][1],r[0][0]-.07),(w,r[1][1],r[1][0]-.07),(-w,r[1][1],r[1][0]-.07)],[(.345,.40),(.52,.40),(.52,.25),(.345,.25)],(0,.3,-1))
for s in(1,-1): quad([(s*.95,r[0][1],r[0][0]),(s*.95,r[0][1],r[0][0]-.07),(s*w,r[1][1],r[1][0]-.07),(s*w,r[1][1],r[1][0])],[grey]*4,(s,0,0))
quad([(-w,r[1][1],r[1][0]),(w,r[1][1],r[1][0]),(w,r[1][1],r[1][0]-.07),(-w,r[1][1],r[1][0]-.07)],[grey]*4,(0,1,0))
for s in(1,-1): box(min(s*.92,s*1.16),max(s*.92,s*1.16),1.9,2.12,5.35,5.85,green)                                    # cheeks beside the ramp
# canopy
zb,zf,ze=-2.55,2.35,-3.1;cu=lambda z:.532+(zf-z)/(zf-zb)*.39;e,t=(1.22,1.66),(.80,2.26)
for z0,z1 in((zb,-.1),(-.1,zf)):
    for s,v0,v1 in((1,.365,.305),(-1,.125,.185)): quad([(s*e[0],e[1],z0),(s*e[0],e[1],z1),(s*t[0],t[1],z1),(s*t[0],t[1],z0)],[(cu(z0),v0),(cu(z1),v0),(cu(z1),v1),(cu(z0),v1)],(s,.5,0))
    quad([(-t[0],t[1],z0),(t[0],t[1],z0),(t[0],t[1],z1),(-t[0],t[1],z1)],[(cu(z0),.185),(cu(z0),.305),(cu(z1),.305),(cu(z1),.185)],(0,1,0))
    for s in(1,-1): quad([(s*(e[0]-.04),e[1],z0),(s*(e[0]-.04),e[1],z1),(s*(t[0]-.03),t[1]-.04,z1),(s*(t[0]-.03),t[1]-.04,z0)],[dark]*4,(-s,-.5,0))
    quad([(-t[0],t[1]-.04,z0),(t[0],t[1]-.04,z0),(t[0],t[1]-.04,z1),(-t[0],t[1]-.04,z1)],[dark]*4,(0,-1,0))
quad([(-t[0],t[1],zb),(t[0],t[1],zb),(e[0],e[1],ze),(-e[0],e[1],ze)],[(.925,.20),(.925,.29),(.985,.355),(.985,.135)],(0,.5,-1))
for s in(1,-1): tri([(s*t[0],t[1],zb),(s*e[0],e[1],zb),(s*e[0],e[1],ze)][::(1 if s<0 else -1)],[(.922,.19),(.922,.13),(.98,.13)])
# wheelhouse, leaning windscreen
x,y0,y1,z0,z1,z2=.68,1.60,3.45,-4.95,-3.62,-3.45
quad([(-x,y0,z1),(x,y0,z1),(x,2.65,z1),(-x,2.65,z1)],[(.005,.232),(.143,.232),(.143,.14),(.005,.14)],(0,0,1));quad([(-x,2.65,z1),(x,2.65,z1),(x,y1,z2),(-x,y1,z2)],[(.005,.14),(.143,.14),(.143,.058),(.005,.058)],(0,0,1))
for s in(1,-1):
    quad([(s*x,y0,z0),(s*x,y0,z1),(s*x,2.65,z1),(s*x,2.65,z0)],[(.295,.232),(.18,.232),(.18,.14),(.295,.14)],(s,0,0));quad([(s*x,2.65,z0),(s*x,2.65,z1),(s*x,y1,z2),(s*x,y1,z0)],[(.295,.14),(.18,.14),(.165,.058),(.295,.058)],(s,0,0))
quad([(-x,y0,z0),(x,y0,z0),(x,y1,z0),(-x,y1,z0)],[(.315,.232),(.455,.232),(.455,.058),(.315,.058)],(0,0,-1))
quad([(-x-.06,y1,z0-.06),(x+.06,y1,z0-.06),(x+.06,y1,z2+.10),(-x-.06,y1,z2+.10)],[(.01,.39),(.135,.39),(.135,.25),(.01,.25)],(0,1,0))
for p,n in(([(-x-.06,y1-.07,z2+.10),(x+.06,y1-.07,z2+.10),(x+.06,y1,z2+.10),(-x-.06,y1,z2+.10)],(0,0,1)),([(-x-.06,y1-.07,z0-.06),(x+.06,y1-.07,z0-.06),(x+.06,y1,z0-.06),(-x-.06,y1,z0-.06)],(0,0,-1))): quad(p,[grey]*4,n)
for s in(1,-1): quad([(s*(x+.06),y1-.07,z0-.06),(s*(x+.06),y1-.07,z2+.1),(s*(x+.06),y1,z2+.1),(s*(x+.06),y1,z0-.06)],[grey]*4,(s,0,0));quad([(s*(x+.06),y1-.07,z0-.06),(s*(x+.06),y1-.07,z2+.1),(s*(x-.0),y1-.07,z2+.1),(s*x,y1-.07,z0-.06)],[dark]*4,(0,-1,0))
for s in(1,-1): cyl(s*.84,-4.75,1.6,3.75,.075,8);cyl(s*1.05,-5.35,1.6,1.82,.07,8);cyl(s*1.22,-.3,1.65,1.83,.06,8);cyl(s*1.14,4.6,1.88,2.04,.06,8)       # exhausts, bollards
cyl(.30,-4.45,y1,3.72,.05,8);cyl(.30,-4.45,3.72,3.95,.26,14)                                                                          # radar
box(-.42,-.39,y1,5.3,-4.72,-4.69,dark);box(-.35,.35,1.6,1.78,-5.6,-5.15,green)
P=np.array(T);P[:,:,1]-=DR;A=np.array(UV);A[:,:,1]=1-A[:,:,1]
n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);n/=np.linalg.norm(n,axis=1)[:,None]
L=['# Royal Navy LCVP, original model for the Boat Deck mod','o rn_lcvp'];i=0
L+=['v %.6f %.6f %.6f'%tuple(q) for q in (P*M).reshape(-1,3)]+['vt %.5f %.5f'%tuple(q) for q in A.reshape(-1,2)]+['vn %.4f %.4f %.4f'%tuple(q) for q in n]
L+=['f '+' '.join('%d/%d/%d'%(3*k+j,3*k+j,k+1) for j in(1,2,3)) for k in range(len(P))]
open(sys.argv[2],'w',newline='\n').write('\n'.join(L)+'\n');print(len(P),'triangles',P.reshape(-1,3).min(0).round(2),P.reshape(-1,3).max(0).round(2))
if len(sys.argv)>3:
    sys.argv=['x',sys.argv[1],sys.argv[3]];from lc_view import *
    UV0=A.copy();v=P.reshape(-1,3)*.01488;t=np.arange(len(v)).reshape(-1,3);M2={'r':{'m':(v,t,UV0.reshape(-1,2))}};import lc_view;lc_view.M.update(M2);fr=[]
    for i,e in enumerate(((1.2,.9,.8),(1.2,.5,-1.2),(.2,1.5,.1),(1.2,.15,.1),(.3,.5,1.4),(-.9,-.5,.9))): fn=OUT+'/r%d.png'%i;pic([item('r','m','rn_lcvp_mat')],fn,e);fr.append(fn)
    S=Image.new('RGB',(1800,1680));[S.paste(Image.open(f),(i%2*900,i//2*560)) for i,f in enumerate(fr)];S.resize((1350,1260)).save(OUT+'/sheet4.png')


