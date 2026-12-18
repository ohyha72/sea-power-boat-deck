using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using SeaPower;

namespace BoatDeck
{
    /// <summary>
    /// An optional link to the mod "Euromod Well Deck" (in "Euromod - Anchorchain Expansion Pack"), which floods and pumps
    /// out the well deck of amphibious ships from their right-click menu. A boat type with BoatN_FloodWellDeck=True floods
    /// the dock first, as if the player had chosen "Flood Well Deck". The mod is found by name while the game runs: Boat
    /// Deck does not need it, and without it nothing here happens. If a later version of it changes, the link stops
    /// working and a line in the log says so; Boat Deck itself goes on as before.
    /// </summary>
    internal static class EuromodWellDeck
    {
        private const string PluginType = "Euromod.WellDeck.WellDeckPlugin";
        private const string Flooding = "Flooding";

        private static bool looked, works;
        private static PropertyInfo instance;
        private static FieldInfo states;
        private static MethodInfo supported, execute, settingsOf;

        /// <summary>True when the mod is there and handles this ship.</summary>
        public static bool Handles(ObjectBase ship)
        {
            var plugin = Plugin();
            return plugin != null && Ask(() => (bool)supported.Invoke(plugin, new object[] { ship }), false);
        }

        /// <summary>True when the mod is flooding this ship's dock or has flooded it.</summary>
        public static bool IsFlooded(ObjectBase ship)
        {
            var plugin = Plugin();
            if (plugin == null) return false;
            return Ask(() =>
            {
                var all = states.GetValue(plugin) as IDictionary;
                var compartments = CompartmentsOf(ship);
                return all != null && compartments != null && all.Contains(compartments) && (all[compartments] as string) == Flooding;
            }, false);
        }

        /// <summary>Floods the dock, as the mod's "Flood Well Deck" menu entry does.</summary>
        public static void Flood(ObjectBase ship)
        {
            var plugin = Plugin();
            if (plugin != null) Ask(() => { execute.Invoke(plugin, new object[] { ship, true }); return true; }, false);
        }

        /// <summary>The animations the mod plays for this ship when flooding and pumping out, or null.</summary>
        public static (string flood, string pump) AnimationsOf(ObjectBase ship)
        {
            var plugin = Plugin();
            if (plugin == null) return (null, null);
            return Ask(() =>
            {
                var settings = settingsOf.Invoke(plugin, new object[] { ship });
                var type = settings.GetType();
                return ((string)AccessTools.Field(type, "FloodAnimation")?.GetValue(settings), (string)AccessTools.Field(type, "PumpAnimation")?.GetValue(settings));
            }, ((string)null, (string)null));
        }

        private static object CompartmentsOf(ObjectBase ship) =>
            AccessTools.Field(ship.GetType(), "_compartments")?.GetValue(ship) ?? ship.Compartments;

        /// <summary>The running mod, or null.</summary>
        private static object Plugin()
        {
            if (!looked)
            {
                looked = true;
                var type = AccessTools.TypeByName(PluginType);
                if (type == null) return null;                       // not installed: the usual case, said nowhere
                instance = AccessTools.Property(type, "Instance");
                states = AccessTools.Field(type, "states");
                supported = AccessTools.Method(type, "IsSupportedVessel", new[] { typeof(object) });
                execute = AccessTools.Method(type, "ExecuteMenuAction", new[] { typeof(object), typeof(bool) });
                settingsOf = AccessTools.Method(type, "GetVesselSettings", new[] { typeof(object) });
                works = new MemberInfo[] { instance, states, supported, execute, settingsOf }.All(member => member != null);
                if (works) Report.Info("found Euromod Well Deck: well decks are flooded before their craft are launched or recovered");
                else Report.Warn("Euromod Well Deck has changed: well decks are not flooded automatically");
            }
            return works ? instance.GetValue(null) : null;          // null until that mod has started
        }

        private static T Ask<T>(Func<T> question, T otherwise)
        {
            try { return question(); }
            catch (Exception e)
            {
                works = false;
                Report.Error("talking to Euromod Well Deck; well decks are not flooded automatically from now on", e);
                return otherwise;
            }
        }
    }

    public partial class Deck
    {
        /// <summary>True while a job is waiting or working for a boat type with BoatN_FloodWellDeck=True.</summary>
        private bool NeedsFloodedDock => Jobs.Any(job => job.Boat.FloodWellDeck);

        /// <summary>Called twice a second, and when a job is added: floods the dock if it is not flooded.</summary>
        private void KeepDockFlooded()
        {
            if (!NeedsFloodedDock || !EuromodWellDeck.Handles(Ship) || EuromodWellDeck.IsFlooded(Ship)) return;
            EuromodWellDeck.Flood(Ship);
        }

        /// <summary>
        /// True when the Euromod mod plays this animation itself as it floods or pumps out the dock, so Boat Deck should not
        /// play it again, or close the doors while the dock is still flooded.
        /// </summary>
        private bool EuromodPlays(string animation)
        {
            if (string.IsNullOrEmpty(animation) || !Boats.Any(type => type.FloodWellDeck) || !EuromodWellDeck.Handles(Ship)) return false;
            var (flood, pump) = EuromodWellDeck.AnimationsOf(Ship);
            return string.Equals(animation, flood, StringComparison.OrdinalIgnoreCase) || string.Equals(animation, pump, StringComparison.OrdinalIgnoreCase);
        }
    }
}
