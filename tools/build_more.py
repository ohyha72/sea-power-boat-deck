"""Landing craft for the installed Workshop ships.  py -I build_more.py <mod folder>"""
import sys,os
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from build_overlays import *
m=sys.argv[1]
overlay(m,"usn_lha_tarawa_y2k",["usn_lha_tarawa_y2k"],"Well deck with seven LCM-8, like the Tarawa class of the game.",deck(LCM(1,7),speed=8,launch=150))
overlay(m,"usn_lhd_wasp",["usn_lhd_wasp","usn_lhd_wasp_early"],"Well deck with six LCM-8, one of the documented loads of the class.",deck(LCM(1,6),speed=8,launch=150))
G=dict(OpenAnimation="MoveDownRearGrille",CloseAnimation="MoveUpRearGrille");an=lambda o,c:"OpenAnimation=%s\nCloseAnimation=%s"%(o,c)
overlay(m,"ae_lhd_juan_carlos",["ae_lhd_juan_carlos"],"Four LCM-8. The ship's own LCM-1E, which is very similar, is not in the game.",deck(LCM(1,4),speed=8,launch=150,extra=an("MoveDownRearGrille","MoveUpRearGrille")))
overlay(m,"ran_lhd_canberra",["ran_lhd_canberra","ran_lhd_canberra_late","ran_lhd-cv_canberra","ran_lhd-cv_canberra_late"],"Four LCM-8 in place of the ship's LLC (LCM-1E), which is not in the game.",deck(LCM(1,4),speed=8,launch=150,extra=an("MoveDownRearGrille","MoveUpRearGrille")))
overlay(m,"ita_lhd_trieste",["ita_lhd_trieste","ita_lhd_trieste_saam16","ita_lhd_trieste_saam32"],"Four LCM-8 in place of the ship's LC23, which is not in the game.",deck(LCM(1,4),speed=8,launch=150,extra=an("WellDoors_Open","WellDoors_Close")))
overlay(m,"ae_lpd_galicia",["ae_lpd_galicia"],"Four LCM-8, used until the LCM-1E replaced them.",deck(points((0,-112,180)),LCM(1,4),speed=8,launch=150))
s,n=stowed("BD_LCVP",US,[(-8.7,7.4,-19.7),(8.7,7.4,-19.7)],"s",901,True)
overlay(m,"ae_lsd_galicia",["ae_lsd_galicia"],"The craft that the model shows: two LCM-8 and three LCVP in the dock, two LCVP on deck. None with the loadout Legion, where the model shows none.",
    deck(LCM(1,2,Max=2,Parts="CargoSlot1,CargoSlot2"),LCVP(2,5,Max=5,Parts="CargoSlot3,CargoSlot4,CargoSlot5,"+n,FullParts="LCVP,CargoSlot3,CargoSlot4,CargoSlot5"),speed=6,launch=150),"[DefaultBoatDeckLegion]\n# no landing craft\nMaxSpeed=5\n",s)
NP=[(-8.05,11.32,-3.07),(8.2,10.95,-12.3),(8.2,8.18,-12.3)]
s,n=stowed("BD_LCVP",US,NP,"s",901)
overlay(m,"ae_lst_hernan_cortes",["ae_lst_hernan_cortes"],"Three LCVP at the three boat places of the model, like the Newport class.",deck(points((-17,-3,330),(17,-12,30)),LCVP(1,3,Parts=n),lines=2),s,"[Boats]\nIsVisible=False\n")
s,n=stowed("BD_LCVP",UK,[(-12.9,8.95,-.1),(12.9,8.95,-.1),(-12.9,8.95,-31.6),(12.9,8.95,-31.6)],"s",901,True)
overlay(m,"rn_lph_ocean",["rn_lph_ocean","rn_lph_ocean_09","rn_lph_ocean_asw","rn_lph_ocean_asw_00","rn_lph_ocean_asw_13"],"Four LCVP in davits.",deck(points((-22,0,330),(22,0,30),(-22,-32,330),(22,-32,30)),boat(1,"rn_lc_lcvp",4,"Troops",Parts=n,FullParts="Boats"),launch=150,lines=2),s)
T=["empty","vl","apc","afv-ifv","artillery","tank"];L="Empty,Light vehicles,Armoured personnel carriers,Armoured fighting vehicles,Artillery,Tank"
def eda(i,k,n,first,**q): return boat(i,"fr_%s_empty"%k,n,"fr_%s_%s"%(k,first),Loads=",".join("fr_%s_%s"%(k,t) for t in T),LoadNames=L,**q)
overlay(m,"fr_lhd_mistral",["fr_lhd_mistral"],"One EDA-R and two EDA-S, as the model shows them in the dock. The dock also has room for four EDA-S or two EDA-R.",
    deck("Space=4",eda(1,"edar",1,"tank",Space=2,Parts="Edar_coque+Edar_details+Edar_ecran+Edar_glass",Name="EDA-R"),eda(2,"edas",2,"vl",Parts="Edas_coque+Edas_ecran+Edas_glass",Name="EDA-S"),speed=8,launch=150,extra=an("Open_Radier_Door","Close_Radier_Door")))
write(m,"_info.ini","""[Language_en]
Name=Boat Deck - Workshop landing ships
Description=Gives the amphibious ships of several Workshop mods their landing craft, with a choice of loads. Needs the mod Boat Deck and the mods with the ships.

[Compatibility]
ApproximateVersion=0.9.3""")
print("written")
