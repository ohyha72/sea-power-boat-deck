"""Original model of one American LCVP. It is painted with the game's own texture ships/usn_lcm8/usn_lcm8_mat, which is only referenced.
py -I usn_lcvp.py <libs> <out obj> [<work folder for pictures>]      metres: +z bow, +y up, y 0 = waterline; written in model units."""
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
DR=.75
def U(z): return .042+(5.5-z)/11.*.938
deck=lambda x,z:(U(z),.52+x*.093)
dark=(.12,.80);grey=(.5,.64);green=(.55,.715);light=(.55,.20)
ST=[(-5.45,1.12,1.72,.98,1.05,.78),(-4.6,1.42,1.76,1.22,.72,.40),(-3.3,1.60,1.80,1.40,.48,.10),(-1.5,1.64,1.86,1.46,.38,.0),(.5,1.62,1.95,1.45,.38,.0),(2.4,1.60,2.06,1.42,.45,.06),(3.9,1.54,2.18,1.36,.62,.28),(5.0,1.46,2.28,1.28,.86,.60)]
W=1.22;FL=.78;ZA=-2.7;f=lambda z,i:float(np.interp(z,[q[0] for q in ST],[q[i] for q in ST]))
for a,b in zip(ST,ST[1:]):
    for s in(1,-1):
        P=lambda q,k:{'d':(s*q[1],q[2],q[0]),'c':(s*q[3],q[4],q[0]),'k':(0,q[5],q[0])}[k];sv=lambda q,y:(U(q[0]),.698+(q[2]-y)*.036)
        quad([P(a,'d'),P(b,'d'),P(b,'c'),P(a,'c')],[sv(a,a[2]),sv(b,b[2]),sv(b,b[4]),sv(a,a[4])],(s,-.1,0))
        quad([P(a,'c'),P(b,'c'),P(b,'k'),P(a,'k')],[(U(a[0])*.8+.17,.86),(U(b[0])*.8+.17,.86),(U(b[0])*.8+.17,.95),(U(a[0])*.8+.17,.95)],(s*.3,-1,0))
        for y0,y1 in((-.14,-.02),):
            R=lambda q,y,o:(s*(q[1]+o),q[2]+y,q[0]);quad([R(a,y0,.06),R(b,y0,.06),R(b,y1,.06),R(a,y1,.06)],[light]*4,(s,0,0));quad([R(a,y1,.06),R(b,y1,.06),R(b,y1,0),R(a,y1,0)],[light]*4,(0,1,0));quad([R(a,y0,.06),R(b,y0,.06),R(b,y0,0),R(a,y0,0)],[dark]*4,(0,-1,0))
cuts=sorted({q[0] for q in ST}|{ZA})
for z0,z1 in zip(cuts,cuts[1:]):
    d0,d1,h0,h1=f(z0,1),f(z1,1),f(z0,2),f(z1,2)
    if z1<=ZA+1e-6: quad([(-d0,h0,z0),(d0,h0,z0),(d1,h1,z1),(-d1,h1,z1)],[(.885+(-2.7-z)*.03,.45+x*.04) for x,z in((-d0,z0),(d0,z0),(d1,z1),(-d1,z1))],(0,1,0));continue
    for s in(1,-1):
        quad([(s*d0,h0,z0),(s*W,h0,z0),(s*W,h1,z1),(s*d1,h1,z1)],[deck(s*d0,z0),deck(s*1.34,z0),deck(s*1.34,z1),deck(s*d1,z1)],(0,1,0))
        quad([(s*W,h0,z0),(s*W,FL,z0),(s*W,FL,z1),(s*W,h1,z1)],[(.15+(5-z)*.08,v) for z,v in((z0,.285),(z0,.325),(z1,.325),(z1,.285))],(-s,0,0))
    quad([(-W,FL,z0),(W,FL,z0),(W,FL,z1),(-W,FL,z1)],[(.12+(5-z)*.075,.525+x*.085) for x,z in((-W,z0),(W,z0),(W,z1),(-W,z1))],(0,1,0))
h=f(ZA,2);quad([(-W,FL,ZA),(W,FL,ZA),(W,h,ZA),(-W,h,ZA)],[(.40,.33),(.55,.33),(.55,.285),(.40,.285)],(0,0,1))
q=ST[0];quad([(-q[1],q[2],q[0]),(q[1],q[2],q[0]),(q[3],q[4],q[0]),(-q[3],q[4],q[0])],[(.90,.70),(.97,.70),(.97,.745),(.90,.745)],(0,0,-1));tri([(q[3],q[4],q[0]),(-q[3],q[4],q[0]),(0,q[5],q[0])],[(.6,.9),(.65,.9),(.62,.95)])
# bow ramp, raised
q=ST[-1];z0,z1,yb,yt,w0,w1=5.0,5.62,.82,2.95,1.28,1.40
quad([(-q[3],q[4],q[0]),(q[3],q[4],q[0]),(0,q[5],q[0]),(0,q[5],q[0])],[(.3,.9)]*4,(0,-.2,1))
quad([(-w0,yb,z0+.08),(w0,yb,z0+.08),(w1,yt,z1+.08),(-w1,yt,z1+.08)],[(.45,.25),(.665,.25),(.645,.125),(.465,.125)],(0,-.3,1));quad([(-w0,yb,z0),(w0,yb,z0),(w1,yt,z1),(-w1,yt,z1)],[(.745,.165),(.90,.165),(.90,.075),(.745,.075)],(0,.3,-1))
for s in(1,-1):
    quad([(s*w0,yb,z0),(s*w0,yb,z0+.08),(s*w1,yt,z1+.08),(s*w1,yt,z1)],[light]*4,(s,0,0))
    quad([(s*1.46,2.28,5.0),(s*1.46,1.2,5.0),(s*1.34,1.2,5.03),(s*1.34,2.28,5.03)],[green]*4,(0,0,1))
for s in(1,-1):
    for o in(1,-1): quad([(s*1.28,.82,5.0),(s*1.30,.82,5.02),(s*1.385,2.28,5.43),(s*1.44,2.28,5.0)],[green]*4,(s*o,0,0))
quad([(-w1,yt,z1),(w1,yt,z1),(w1,yt,z1+.08),(-w1,yt,z1+.08)],[light]*4,(0,1,0))
for x in(-.8,0,.8): quad([(x-.05,yb+.1,z0+.15),(x+.05,yb+.1,z0+.15),(x+.05,yt-.05,z1+.13),(x-.05,yt-.05,z1+.13)],[grey]*4,(0,-.3,1))
# engine box, wheel, gun tubs, exhaust, bollards
box(-.46,.46,FL,1.98,-2.35,-1.05,(.55,.16));box(-.36,.36,1.98,2.04,-2.2,-1.2,grey)
box(-1.08,-.68,h,2.55,-3.10,-2.85,(.10,.22));cyl(-.88,-3.22,2.45,2.50,.20,12,dark)                                   # steering stand
def ring(x,z,r,y0,y1,n=14):
    a=np.linspace(0,2*math.pi,n+1)
    for i in range(n):
        p=lambda k,y,g:(x+g*math.cos(a[k]),y,z+g*math.sin(a[k]));o=(math.cos(a[i]+.2),0,math.sin(a[i]+.2))
        quad([p(i,y0,r),p(i+1,y0,r),p(i+1,y1,r),p(i,y1,r)],[(.1,.24),(.12,.24),(.12,.20),(.1,.20)],o);quad([p(i,y0,r-.05),p(i+1,y0,r-.05),p(i+1,y1,r-.05),p(i,y1,r-.05)],[dark]*4,(-o[0],0,-o[2]));quad([p(i,y1,r),p(i+1,y1,r),p(i+1,y1,r-.05),p(i,y1,r-.05)],[light]*4,(0,1,0))
for s in(1,-1): ring(s*.72,-4.15,.46,1.74,2.22);cyl(s*1.0,-5.2,1.72,1.95,.06,8);cyl(s*1.42,4.3,2.2,2.4,.05,8);cyl(s*1.45,.2,1.93,2.1,.05,8)
for z in(3.2,1.2): 
    for s in(1,-1): box(min(s*1.23,s*1.29),max(s*1.23,s*1.29),FL,f(z,2)+.06,z-.05,z+.05,green)                       # frames
box(-.06,.06,.05,.80,-5.15,-3.6,dark,bottom=True);box(-.04,.04,.10,.75,-5.62,-5.30,dark,bottom=True)                # skeg and rudder
P=np.array(T);P[:,:,1]-=DR;A=np.array(UV);A[:,:,1]=1-A[:,:,1]
n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);n/=np.linalg.norm(n,axis=1)[:,None]
L=['# American LCVP, original model for the Boat Deck mod','o usn_lcvp'];i=0
L+=['v %.6f %.6f %.6f'%tuple(q) for q in (P*M).reshape(-1,3)]+['vt %.5f %.5f'%tuple(q) for q in A.reshape(-1,2)]+['vn %.4f %.4f %.4f'%tuple(q) for q in n]
L+=['f '+' '.join('%d/%d/%d'%(3*k+j,3*k+j,k+1) for j in(1,2,3)) for k in range(len(P))]
open(sys.argv[2],'w',newline='\n').write('\n'.join(L)+'\n');print(len(P),'triangles',P.reshape(-1,3).min(0).round(2),P.reshape(-1,3).max(0).round(2))
if len(sys.argv)>3:
    sys.argv=['x',sys.argv[1],sys.argv[3]];from lc_view import *
    UV0=A.copy();v=P.reshape(-1,3)*.01488;t=np.arange(len(v)).reshape(-1,3);M2={'r':{'m':(v,t,UV0.reshape(-1,2))}};import lc_view;lc_view.M.update(M2);fr=[]
    for i,e in enumerate(((1.2,.9,.8),(1.2,.5,-1.2),(.2,1.5,.1),(1.2,.15,.1),(.3,.5,1.4),(-.9,-.5,.9))): fn=OUT+'/r%d.png'%i;pic([item('r','m','usn_lcm8_mat')],fn,e);fr.append(fn)
    S=Image.new('RGB',(1800,1680));[S.paste(Image.open(f),(i%2*900,i//2*560)) for i,f in enumerate(fr)];S.resize((1350,1260)).save(OUT+'/sheet5.png')





