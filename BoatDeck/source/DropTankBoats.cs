using System;
using System.Collections.Generic;
using System.Linq;
using SeaPower;

namespace BoatDeck
{
    /// <summary>A boat that a ship carries as a drop tank: the tank turns into a boat when it hits the water.</summary>
    internal class DropTankBoat
    {
        private readonly WeaponSystemHardpoint station;
        private readonly WeaponBase tank;

        private DropTankBoat(WeaponSystemHardpoint station, WeaponBase tank)
        {
            this.station = station;
            this.tank = tank;
        }

        public string BoatId => tank._ap._onHitWaterSpawn[0].Trim();
        public string Loadout => string.IsNullOrEmpty(tank._ap._spawnLoadout) ? "Default" : tank._ap._spawnLoadout;

        public static List<DropTankBoat> On(ObjectBase ship)
        {
            var found = new List<DropTankBoat>();
            foreach (var station in ship._obp._systems.OfType<WeaponSystemHardpoint>())
                foreach (var weapon in station._weapons)
                {
                    if (weapon == null || weapon._ap == null || weapon._ap._type != Ammunition.Type.Fueltank) continue;
                    var boats = weapon._ap._onHitWaterSpawn;
                    if (boats != null && boats.Length > 0 && !string.IsNullOrEmpty(boats[0])) found.Add(new DropTankBoat(station, weapon));
                }
            return found;
        }

        public void Remove()
        {
            if (!station._weapons.Remove(tank)) return;
            if (station._weapons.Count == 0) station._isEmpty = true;
            station.decreaseLoadedAmmoCount(tank._ap._ammunitionFileName);
            tank.gameObject.SetActive(false);
        }
    }

    // Ships without a boat deck section that still use the drop-tank method.
    // Their boats are counted straight from the weapon stations, so the game saves them itself.
    public partial class Deck
    {
        private static Deck FromDropTanks(ObjectBase ship)
        {
            if (DropTankBoat.On(ship).Count == 0) return null;
            var deck = new Deck { Ship = ship, FromStores = true, CanRecover = false };
            deck.ReadDropTanks();
            return deck.Boats.Count > 0 ? deck : null;
        }

        private void ReadDropTanks()
        {
            foreach (var type in Boats) type.DropTanks.Clear();
            foreach (var dropTank in DropTankBoat.On(Ship))
            {
                var type = Boats.FirstOrDefault(known => known.Id == dropTank.BoatId);
                if (type == null)
                {
                    type = CreateType(dropTank.BoatId, null);
                    if (type == null) continue;
                    type.Load = new Load { Id = dropTank.Loadout, File = type.Id, Loadout = dropTank.Loadout, Name = dropTank.Loadout };
                    type.Loads.Add(type.Load);
                    Boats.Add(type);
                }
                type.DropTanks.Add(dropTank);
            }

            foreach (var type in Boats)
            {
                type.Max = type.Capacity = Math.Max(type.Capacity, type.DropTanks.Count);
                type.Ready = Math.Max(0, type.DropTanks.Count - Jobs.Count(job => job.Boat == type));
            }
            Space = Boats.Sum(type => type.Capacity);
        }

        /// <summary>For ships that have both: the boat deck takes over.</summary>
        private void RemoveDropTanks()
        {
            foreach (var dropTank in DropTankBoat.On(Ship)) dropTank.Remove();
        }
    }
}
