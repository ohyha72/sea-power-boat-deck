using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SeaPower;
using UnityEngine;

namespace BoatDeck
{
    // Reads a deck from the ship file. All keys are explained in README.md.
    public partial class Deck
    {
        /// <summary>The ship file as the game sees it, with the changes of all mods, or null.</summary>
        internal static IniHandler ShipFile(string name) => string.IsNullOrEmpty(name) ? null : Utils.GetSOP("vessels", name)?._ini;

        /// <summary>
        /// The section for a ship with this loadout, or null. A section for the loadout wins over the general one.
        /// [DefaultBoatDeck] is for decks added to somebody else's ship: it only counts when nobody has made a [BoatDeck] for it.
        /// </summary>
        internal static string SectionFor(IniHandler ini, string loadout)
        {
            var candidates = new[] { "BoatDeck" + loadout, "BoatDeck", "DefaultBoatDeck" + loadout, "DefaultBoatDeck" };
            return candidates.FirstOrDefault(ini.doesSectionExist);
        }

        internal static bool HasSection(ObjectBase ship)
        {
            var ini = ShipFile(ship?.getObjectIniName());
            return ini != null && SectionFor(ini, ship._obp?._loadoutVariant) != null;
        }

        /// <summary>True when the ship has a deck with at least one of its loadouts.</summary>
        internal static bool HasAnySection(string shipFile)
        {
            var ini = ShipFile(shipFile);
            return ini != null && ini.getNamesOfAllSections().Any(name =>
                name.StartsWith("BoatDeck", StringComparison.Ordinal) || name.StartsWith("DefaultBoatDeck", StringComparison.Ordinal));
        }

        private static Deck FromShipFile(ObjectBase ship)
        {
            string shipName = ship.getObjectIniName();
            var ini = ShipFile(shipName);
            string section = ini == null ? null : SectionFor(ini, ship._obp._loadoutVariant);
            if (section == null) return null;

            var deck = new Deck
            {
                Ship = ship,
                MaxSpeed = ini.readValue(section, "MaxSpeed", 10f, false),
                RecoveryRange = ini.readValue(section, "RecoveryRange", 0.3f, false),
                Rendezvous = ini.readValue(section, "Rendezvous", true, false),
                AlongsideDistance = Mathf.Max(5f, ini.readValue(section, "AlongsideDistance", 60f, false)),
                RendezvousSpeed = Mathf.Max(0f, ini.readValue(section, "RendezvousSpeed", 0f, false)),
                RendezvousAvoidance = ini.readValue(section, "RendezvousAvoidance", false, false),
                CanRecover = ini.readValue(section, "CanRecover", true, false),
                SimultaneousJobs = Mathf.Max(1, ini.readValue(section, "SimultaneousLaunches", 1, false)),
                launchTelegraph = ini.readValue(section, "LaunchTelegraph", 1, false),
                replaceStores = ini.readValue(section, "ReplaceStores", true, false),
                openAnimation = ini.readValue(section, "OpenAnimation", "", false).Trim(),
                closeAnimation = ini.readValue(section, "CloseAnimation", "", false).Trim(),
                animations = new ShipAnimations(ship)
            };
            for (int i = 1; ini.doesKeyExist(section, "LaunchPoint" + i); i++)
            {
                string point = "LaunchPoint" + i;
                deck.launchPoints.Add(new LaunchPoint
                {
                    Position = ini.readValue(section, point, Vector3.zero, false),
                    Heading = ini.readValue(section, point + "_Heading", 180f, false),
                    Area = ReadSize(ini.readValue(section, point + "_Area", "", false), shipName + ": " + point + "_Area"),
                    LaunchAnimation = ini.readValue(section, point + "_LaunchAnimation", "", false).Trim(),
                    RecoveryAnimation = ini.readValue(section, point + "_RecoveryAnimation", "", false).Trim()
                });
            }
            deck.Boats.AddRange(ReadBoats(ini, section, shipName, out float space));
            deck.Space = space;

            deck.PrepareParts(ini, shipName);
            deck.animations.AddFiles(SplitList(ini.readValue(section, "AnimationFiles", "", false), ','));
            deck.CheckAnimations(shipName);
            deck.RestoreSavedBoats();
            if (deck.Boats.Count == 0) return null;
            deck.ShowStowedBoats();
            return deck;
        }

        /// <summary>The boats of a deck section. Also used by the mission editor, where there is no ship yet.</summary>
        internal static List<BoatType> ReadBoats(IniHandler ini, string section, string shipName, out float space)
        {
            float launchTime = ini.readValue(section, "LaunchTime", 120f, false);
            float recoveryTime = ini.readValue(section, "RecoveryTime", 180f, false);
            float turnaroundTime = ini.readValue(section, "TurnaroundTime", 600f, false);

            var types = new List<BoatType>();
            for (int i = 1; ini.doesKeyExist(section, "Boat" + i); i++)
            {
                string boat = "Boat" + i;
                string id = ini.readValue(section, boat, "", false).Trim();
                var type = CreateType(id, ini.readValue(section, boat + "_Name", "", false));
                if (type == null)
                {
                    Report.Warn(shipName + ": " + boat + "=" + id + " is not a ship or submarine in any enabled mod; skipped");
                    continue;
                }

                type.Capacity = type.Ready = Mathf.Max(0, ini.readValue(section, boat + "_Count", 1, false));
                type.Max = ini.readValue(section, boat + "_Max", 0, false);
                type.Space = Mathf.Max(0.01f, ini.readValue(section, boat + "_Space", 1f, false));
                type.Variants = ini.readValue(section, boat + "_Variant", "Default", false);
                type.LaunchTime = ini.readValue(section, boat + "_LaunchTime", launchTime, false);
                type.RecoveryTime = ini.readValue(section, boat + "_RecoveryTime", recoveryTime, false);
                type.TurnaroundTime = ini.readValue(section, boat + "_TurnaroundTime", turnaroundTime, false);
                type.LaunchPoints = ReadNumbers(ini.readValue(section, boat + "_LaunchPoint", "", false), shipName + ": " + boat + "_LaunchPoint");
                type.LaunchAnimations = ListWithGaps(ini.readValue(section, boat + "_LaunchAnimations", "", false));
                type.RecoveryAnimations = ListWithGaps(ini.readValue(section, boat + "_RecoveryAnimations", "", false));
                type.PartsOnlyWhileMoving = ini.readValue(section, boat + "_ShowParts", "Aboard", false).Trim().Equals("Moving", StringComparison.OrdinalIgnoreCase);
                type.SpawnHeading = ini.readValue(section, boat + "_SpawnHeading", 0f, false);
                type.FloodWellDeck = ini.readValue(section, boat + "_FloodWellDeck", false, false);
                if (ini.doesKeyExist(section, boat + "_MeetingPoint"))
                    type.MeetingPoint = ini.readValue(section, boat + "_MeetingPoint", Vector3.zero, false);
                type.Parts = SplitList(ini.readValue(section, boat + "_Parts", "", false), ',').Select(partsOfOneBoat => SplitList(partsOfOneBoat, '+')).ToArray();
                type.FullParts = SplitList(ini.readValue(section, boat + "_FullParts", "", false), ',');

                ReadLoads(type, shipName + ": " + boat + "_Loads",
                    wanted: SplitList(ini.readValue(section, boat + "_Loads", "", false), ','),
                    names: ini.readValue(section, boat + "_LoadNames", "", false).Split(','),
                    firstChoice: ini.readValue(section, boat + "_Loadout", "Default", false).Trim());
                types.Add(type);
            }

            space = Mathf.Max(ini.readValue(section, "Space", 0f, false), types.Sum(type => type.Capacity * type.Space));
            foreach (var type in types)
            {
                int thatFit = Mathf.FloorToInt(space / type.Space + Tolerance);
                type.Max = type.Max <= 0 ? thatFit : Mathf.Clamp(type.Max, type.Capacity, Mathf.Max(type.Capacity, thatFit));
            }
            return types;
        }

        /// <summary>Null when there is no ship or submarine file with this name.</summary>
        private static BoatType CreateType(string id, string name)
        {
            var unit = string.IsNullOrEmpty(id) ? null : Utils.GetSOP("vessels", id);
            if (unit == null) return null;
            bool isSubmarine = unit._objectType == ObjectBase.ObjectType.Submarine;
            if (!isSubmarine && unit._objectType != ObjectBase.ObjectType.Vessel) return null;

            if (string.IsNullOrEmpty(name)) name = string.IsNullOrEmpty(unit.DefaultName) ? id : unit.DefaultName;
            float length = Mathf.Max(5f, unit._ini.readValue("General", "Length", 10f, false));
            return new BoatType { Id = id, Name = name, IsSubmarine = isSubmarine, Length = length };
        }

        /// <summary>Fills in what a boat can be launched with: the loads named in the key, or else all loadouts of its ship file.</summary>
        private static void ReadLoads(BoatType type, string keyForMessages, string[] wanted, string[] names, string firstChoice)
        {
            var loadouts = Utils.GetLoadouts(ShipFile(type.Id));

            for (int i = 0; i < wanted.Length; i++)
            {
                string id = wanted[i];
                string name = i < names.Length ? names[i].Trim() : "";

                string loadout = loadouts.Keys.FirstOrDefault(key => key.Trim().Equals(id, StringComparison.OrdinalIgnoreCase));
                if (loadout != null)
                {
                    AddLoad(id, type.Id, loadout, name);
                    continue;
                }

                // not a loadout of this boat, so it must be "other_ship_file" or "other_ship_file:loadout"
                var fileAndLoadout = id.Split(':');
                string file = fileAndLoadout[0].Trim();
                var other = CreateType(file, null);
                if (other == null) Report.Warn(keyForMessages + " names " + id + ", which is neither a loadout of " + type.Id + " nor a ship file; skipped");
                else AddLoad(id, file, fileAndLoadout.Length > 1 ? fileAndLoadout[1].Trim() : "Default", name != "" ? name : other.Name);
            }

            if (wanted.Length == 0)
            {
                foreach (string loadout in loadouts.Keys.Where(key => key.Trim() != "")) AddLoad(loadout.Trim(), type.Id, loadout, "");
                // many ship files have a "Default" loadout that is not in their own list
                if (type.FindLoad(firstChoice) == null) AddLoad(firstChoice, type.Id, firstChoice, "");
            }
            if (type.Loads.Count == 0) AddLoad(firstChoice, type.Id, firstChoice, "");
            type.Load = type.FindLoad(firstChoice) ?? type.Loads[0];

            void AddLoad(string id, string file, string loadout, string name)
            {
                if (type.FindLoad(id) != null) return;
                if (name == "") name = loadouts.TryGetValue(loadout, out var known) ? known.DisplayName : loadout;
                int troops = ShipFile(file)?.readValue("Cargo_" + loadout, "TransportCapacity", 0, false) ?? 0;
                type.Loads.Add(new Load { Id = id, File = file, Loadout = loadout, Name = name, Troops = Mathf.Max(0, troops) });
            }
        }

        /// <summary>Checks the names of the parts that show stowed boats, and switches on those that are hidden for players without this mod.</summary>
        private void PrepareParts(IniHandler ini, string shipName)
        {
            foreach (var type in Boats)
                foreach (var name in type.AllParts)
                {
                    if (!Ship._obp._objectsDictionary.TryGetValue(name, out var part) || part == null)
                    {
                        bool isCargoSlot = name.StartsWith("CargoSlot", StringComparison.Ordinal);      // empty with some loadouts
                        if (!isCargoSlot) Report.Warn(shipName + ": the parts of " + type.Id + " name an unknown submodel " + name);
                        continue;
                    }
                    bool hiddenInFile = !ini.readValue(name, "IsVisible", true, false);
                    if (hiddenInFile && part.TryGetComponent<MeshRenderer>(out var renderer)) renderer.enabled = true;
                }
        }

        /// <summary>Warns about animations the ship does not have, and about place animations that do not fit the parts.</summary>
        private void CheckAnimations(string shipName)
        {
            var names = new List<string> { openAnimation, closeAnimation };
            names.AddRange(launchPoints.SelectMany(point => new[] { point.LaunchAnimation, point.RecoveryAnimation }));
            foreach (var type in Boats)
            {
                names.AddRange(type.LaunchAnimations.Concat(type.RecoveryAnimations));
                foreach (var list in new[] { type.LaunchAnimations, type.RecoveryAnimations })
                    if (type.Parts.Length > 0 && list.Length > 0 && list.Length != type.Parts.Length)
                        Report.Warn(shipName + ": " + type.Id + " has " + type.Parts.Length + " parts but " + list.Length + " animations for them");
            }
            foreach (var name in names.Where(name => !string.IsNullOrEmpty(name)).Distinct()) animations.Find(name);
        }

        /// <summary>"width,length" in metres.</summary>
        private static Vector2 ReadSize(string text, string keyForMessages)
        {
            var numbers = SplitList(text, ',');
            if (numbers.Length == 0) return Vector2.zero;
            if (numbers.Length == 2
                && float.TryParse(numbers[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float width)
                && float.TryParse(numbers[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float length))
                return new Vector2(Mathf.Max(0, width), Mathf.Max(0, length));
            Report.Warn(keyForMessages + " should be width,length in metres, not '" + text + "'");
            return Vector2.zero;
        }

        /// <summary>"1" or "1,3".</summary>
        private static int[] ReadNumbers(string text, string keyForMessages)
        {
            var numbers = new List<int>();
            foreach (var item in SplitList(text, ','))
            {
                if (int.TryParse(item, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)) numbers.Add(number);
                else Report.Warn(keyForMessages + ": '" + item + "' is not a number");
            }
            return numbers.ToArray();
        }

        /// <summary>A list separated by commas in which an entry may be empty, such as "a,,c".</summary>
        private static string[] ListWithGaps(string text) => text.Trim() == "" ? new string[0] : text.Split(',').Select(item => item.Trim()).ToArray();

        private static string[] SplitList(string text, char separator) => text.Split(separator).Select(item => item.Trim()).Where(item => item != "").ToArray();
    }
}
