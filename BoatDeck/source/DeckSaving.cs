using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace BoatDeck
{
    // Saved games have one key in the ship's own section of the save file:
    //   BoatDeck=<boat>,<ready>/<carried at the start>/<load>,<seconds of service left>,...|<next boat>...
    // The load is left out when the boat has only one. A mission file can have the same key to change the boats of
    // one ship; the mission editor writes it.
    public partial class Deck
    {
        /// <summary>What was loaded for ships whose deck has not been read yet.</summary>
        private static readonly Dictionary<ObjectBase, string> SavedTexts = new Dictionary<ObjectBase, string>();

        /// <summary>The text for the saved game, or null when the game saves the boats itself.</summary>
        internal string ToSavedText()
        {
            if (FromStores) return null;
            return string.Join("|", Boats.Select(type =>
            {
                // dock work is not saved: boats waiting for launch are back on board after loading
                int launching = Jobs.Count(job => job.Boat == type && job.Kind == JobKind.Launch);
                string text = SavedText(type, type.Ready + launching, type.Capacity);
                var service = type.Servicing.ToList();
                // a boat being lifted aboard is out of the water already: it is saved as in service
                service.AddRange(Jobs.Where(job => job.Boat == type && job.Kind == JobKind.Recover && job.IsAnimating).Select(job => type.TurnaroundTime));
                foreach (float seconds in service) text += "," + seconds.ToString("0", CultureInfo.InvariantCulture);
                return text;
            }));
        }

        internal static string SavedText(BoatType type, int ready, int carried)
        {
            string text = type.Id + "," + ready.ToString(CultureInfo.InvariantCulture) + "/" + carried.ToString(CultureInfo.InvariantCulture);
            return type.Loads.Count > 1 ? text + "/" + type.Load.Id : text;
        }

        internal static void Restore(ObjectBase ship, string text)
        {
            SavedTexts[ship] = text;
            if (!All.TryGetValue(ship, out var deck)) return;        // it is used when the deck is read
            deck.RestoreSavedBoats();
            deck.ShowStowedBoats();
        }

        private void RestoreSavedBoats()
        {
            if (!SavedTexts.TryGetValue(Ship, out var text)) return;
            SavedTexts.Remove(Ship);
            if (!SetBoats(Boats, Space, text)) Report.Warn(Ship.getObjectIniName() + ": no boat in '" + text + "' is known");
        }

        private static void ForgetSavedDecksOfMissingShips()
        {
            foreach (var gone in SavedTexts.Keys.Where(ship => ship == null).ToList()) SavedTexts.Remove(gone);
        }

        /// <summary>Sets boats to what a saved key says, as far as they fit. Boats the key does not name are not carried.</summary>
        /// <returns>False, without changes, when the key names no known boat.</returns>
        internal static bool SetBoats(List<BoatType> types, float space, string text)
        {
            var entries = new List<KeyValuePair<BoatType, string[]>>();
            foreach (var entry in text.Split('|'))
            {
                var fields = entry.Split(',');
                var type = types.FirstOrDefault(known => known.Id.Equals(fields[0].Trim(), StringComparison.OrdinalIgnoreCase));
                if (type != null && fields.Length > 1) entries.Add(new KeyValuePair<BoatType, string[]>(type, fields));
            }
            if (entries.Count == 0) return false;

            foreach (var type in types)
            {
                if (!entries.Any(entry => entry.Key == type)) type.Capacity = 0;
                type.Ready = 0;
                type.Servicing.Clear();
            }

            float spaceLeft = space + Tolerance;
            foreach (var entry in entries)
            {
                var type = entry.Key;
                var numbers = entry.Value[1].Split(new[] { '/' }, 3);        // ready, carried at the start, load
                if (!TryParse(numbers[0], out int ready)) continue;
                if (numbers.Length > 1 && TryParse(numbers[1], out int carried)) type.Capacity = Mathf.Clamp(carried, 0, type.Max);
                if (numbers.Length > 2) type.Load = type.FindLoad(numbers[2]) ?? type.Load;

                type.Ready = Mathf.Clamp(ready, 0, Mathf.Min(type.Max, Mathf.FloorToInt(spaceLeft / type.Space)));
                spaceLeft -= type.Ready * type.Space;

                foreach (var serviceTime in entry.Value.Skip(2))
                {
                    bool fits = type.Ready + type.Servicing.Count < type.Max && spaceLeft >= type.Space;
                    if (!fits || !float.TryParse(serviceTime, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds)) continue;
                    type.Servicing.Add(seconds);
                    spaceLeft -= type.Space;
                }
            }
            return true;
        }

        private static bool TryParse(string text, out int number) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
    }

    /// <summary>Adds our key when the game writes the ships of a saved game.</summary>
    [HarmonyPatch(typeof(SaveLoadManager), "WriteUnitData")]
    internal static class SavePatch
    {
        private static void Postfix(IniHandler ini, List<ObjectBase> units, string sideAndType, SaveLoadManager.SaveType ____saveType)
        {
            if (____saveType != SaveLoadManager.SaveType.InGame) return;     // saved games only, never mission files
            try
            {
                foreach (var unit in units)
                {
                    if (unit == null || string.IsNullOrEmpty(unit._sectionName) || !unit._sectionName.StartsWith(sideAndType)) continue;
                    string text = Deck.Of(unit)?.ToSavedText();
                    if (text != null) ini.writeValue(unit._sectionName, "BoatDeck", text);
                }
            }
            catch (Exception e) { Report.Error("saving", e); }
        }
    }

    /// <summary>Reads our key when the game loads a ship from a saved game or a mission.</summary>
    [HarmonyPatch(typeof(SaveLoadManager), nameof(SaveLoadManager.LoadAdditionalUnitData))]
    internal static class LoadPatch
    {
        private static void Postfix(ObjectBase obj, string pvKey)
        {
            try
            {
                if (!(obj is Vessel || obj is Submarine)) return;
                string text = Singleton<SceneCreator>.Instance.MissionIni.readValue(pvKey, "BoatDeck", "", false);
                if (!string.IsNullOrEmpty(text)) Deck.Restore(obj, text);
            }
            catch (Exception e) { Report.Error("loading", e); }
        }
    }
}
