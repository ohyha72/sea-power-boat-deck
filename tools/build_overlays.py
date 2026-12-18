"""Overlays that give ships a boat deck with landing craft.  py -I build_overlays.py <mod folder>   (metres; y = keel height of a stowed boat)"""
import sys,os
K=.01488
v3=lambda *a:",".join("%.5f"%(x*K) for x in a)
def write(mod,rel,t):
    p=os.path.join(mod,*rel.split("/"));os.makedirs(os.path.dirname(p),exist_ok=True);open(p,"w",encoding="utf-8",newline="\r\n").write(t.strip()+"\n")
US=dict(ResourcesMeshFolder="assets/models/vessels/boatdeck/",RootMesh="usn_lcvp.obj",Mesh="usn_lcvp",ResourcesMaterialFolder="ships/usn_lcm8/",Material="usn_lcm8_mat")
UK=dict(ResourcesMeshFolder="assets/models/vessels/boatdeck/",RootMesh="rn_lcvp.obj",Mesh="rn_lcvp",ResourcesMaterialFolder="ships/rn_lcvp/",Material="rn_lcvp_mat")
def sub(name,kind,x,y,z,rot="0,0,0",hidden=False): return "[%s]\n"%name+("IsVisible=False\n" if hidden else "")+"\n".join("%s=%s"%q for q in kind.items())+"\nPosition=%s\nRotation=%s\n"%(v3(x,y+(.75 if kind is US else .62),z),rot)
def stowed(prefix,kind,places,style,first,hidden=False):
    """style 'n': numbered list in [Models]; 's': [Submodels]"""
    names=["%s_%d"%(prefix,i+1) for i in range(len(places))];l=["SubModel%d=%s"%(first+i,n) for i,n in enumerate(names)]
    head="[Models]\nNumberOfSubModels=%d\n"%(first+len(places)-1)+"\n".join(l) if style=="n" else "[Submodels]\n"+"\n".join(l)
    return head+"\n\n"+"\n".join(sub(n,kind,*p,hidden=hidden) for n,p in zip(names,places)),",".join(names)
LCM=lambda i,n,**k:boat(i,"usn_lc_lcm8",n,"Vehicles",**k)
LCVP=lambda i,n,**k:boat(i,"usn_lc_lcvp",n,"Troops",**k)
def boat(i,idn,n,load,**k): return "\n".join(["Boat%d=%s"%(i,idn),"Boat%d_Count=%d"%(i,n),"Boat%d_Loadout=%s"%(i,load)]+["Boat%d_%s=%s"%(i,a,b) for a,b in k.items()])
def deck(*l,speed=5,launch=180,recover=240,turn=900,lines=1,rng=.3,name="DefaultBoatDeck",extra=""):
    return "[%s]\nMaxSpeed=%g\nRecoveryRange=%g\nLaunchTime=%d\nRecoveryTime=%d\nTurnaroundTime=%d\nSimultaneousLaunches=%d\n"%(name,speed,rng,launch,recover,turn,lines)+(extra+"\n" if extra else "")+"\n".join(l)+"\n"
def points(*l): return "\n".join("LaunchPoint%d=%s\nLaunchPoint%d_Heading=%g"%(i+1,v3(x,0,z),i+1,h) for i,(x,z,h) in enumerate(l))
def overlay(mod,fn,targets,note,*parts): write(mod,"vessels_overwrite/%s.ini"%fn,"#!extend "+", ".join("vessels/%s.ini"%t for t in targets)+"\n# "+note+"\n\n"+"\n".join(parts))
if __name__=="__main__":
    m=sys.argv[1]
    overlay(m,"usn_lha_tarawa",["usn_lha_tarawa"],"Well deck with seven LCM-8, one of the documented loads of the class.",deck(LCM(1,7),speed=8,launch=150))
    s,n=stowed("BD_LCVP",US,[(-5.03,14.16,2.99),(0,14.16,2.99),(7.49,10.79,-9.1)],"n",25,True)
    overlay(m,"usn_lpd_austin",["usn_lpd_austin"],"Well deck with four LCM-8; three LCVP on deck, put over the side by the crane.",deck(points((0,-103,180),(-20,0,330)),LCM(1,4,Max=4,LaunchPoint=1),LCVP(2,3,Max=3,LaunchPoint=2,LaunchTime=420,RecoveryTime=420,Parts=n,FullParts="LCVP,Boats"),speed=6,launch=150,lines=2),s)
    overlay(m,"usn_lka_charleston",["usn_lka_charleston"],"Four LCM-8 on deck, put over the side by the heavy booms. The default loadout now shows them as well.",deck(points((21,38,30),(-21,38,330),(21,-34,30),(-21,-34,330)),LCM(1,4,Parts="CargoSlot1,CargoSlot2,CargoSlot3,CargoSlot4"),speed=4,launch=600,recover=600,lines=2),
        "[Cargo_Default]\n"+"\n".join("Slot%d=USN_LCM_Slot"%i for i in(1,2,3,4))+"\nHoldType=MilitaryCargo\n")
    NP=[(-8.05,11.32,-3.07),(8.2,10.95,-12.3),(8.2,8.18,-12.3)]
    s,n=stowed("BD_LCVP",US,NP,"n",25)
    overlay(m,"usn_lst_newport",["usn_lst_newport"],"Three LCVP at the three boat places of the model, instead of its launches.",deck(points((-17,-3,330),(17,-12,30)),LCVP(1,3,Parts=n),lines=2),s,"[Boats]\nIsVisible=False\n")
    s,n=stowed("BD_LCVP",UK,[(-10.15,12.14,.25),(10.15,12.14,.25),(-9.6,12.70,22.65),(9.6,12.70,22.65)],"s",43,True)
    overlay(m,"rn_lpd_fearless",["rn_lpd_fearless"],"Four LCVP in davits. The four large landing craft of the dock (LCU Mk 9) are not in the game.",deck(points((-19,0,330),(19,0,30),(-19,22,330),(19,22,30)),boat(1,"rn_lc_lcvp",4,"Troops",Parts=n,FullParts="LCVP"),launch=150,lines=2),s)
    s,n=stowed("BD_LCVP",US,[(-4.9,8.37,-28.8),(4.9,8.37,-28.8)],"s",51,True)
    overlay(m,"plan_lst_yukan",["plan_lst_yukan"],"Two LCVP in davits.",deck(points((-14,-29,330),(14,-29,30)),LCVP(1,2,Loads="Troops,Empty",Parts=n,FullParts="Boats"),lines=2),s)
    print("overlays written")

