using System;
using System.Collections.Generic;
using SeaPower;

namespace BoatDeck
{
    /// <summary>All texts. Any mod can translate them with language_xx/boat_deck.ini, section [BoatDeck].</summary>
    internal static class Texts
    {
        private static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            // both windows
            ["Title"] = "Boat Deck",
            ["Boat"] = "Boat",
            ["Capacity"] = "Boat capacity",
            ["Load"] = "Load",
            ["LoadHelp"] = "What the boat carries when it is launched.",
            ["UpTo"] = "up to {0}",

            // the tab: the deck
            ["DockInUse"] = "Dock in use",
            ["Speed"] = "Ship speed",
            ["SpeedHelp"] = "Boats are launched and recovered only up to this speed.",
            ["RecoverAllHelp"] = "Calls back every boat in the water and recovers them as they arrive.",
            ["OneWay"] = "This ship uses older drop-tank boats, which cannot be recovered.",
            ["LaunchFailed"] = "The boat could not be launched. Details are in the log.",
            ["RecoveryFailed"] = "The boat could not be recovered. Details are in the log.",

            // the tab: dock work
            ["Queue"] = "Dock work",
            ["Launching"] = "Launching",
            ["Recovering"] = "Recovering",
            ["Returning"] = "Returning",
            ["Service"] = "Service",
            ["Queued"] = "queued",
            ["Cancel"] = "Cancel",
            ["TooFast"] = "waiting: slow to {0} kn",
            ["OutOfRange"] = "waiting: bring within {0} nm",
            ["TooShallow"] = "waiting: water too shallow",
            ["NotClear"] = "waiting: area not clear",
            ["Alongside"] = "waiting: boat coming alongside",
            ["DeckFull"] = "waiting: no room on deck",
            ["ShipSinking"] = "stopped: ship is sinking",

            // the tab: boats in the water
            ["AtSea"] = "In the water",
            ["NoneAtSea"] = "None of this ship's boat types are in the water.",
            ["Recover"] = "Recover",
            ["RecoverHelp"] = "Calls the boat back and recovers it when it arrives.",
            ["Select"] = "Select",

            // the mission editor
            ["EditorOpen"] = "Open boat deck",
            ["EditorClose"] = "Close boat deck",
            ["EditorHelp"] = "Choose which boats this ship carries",
            ["CustomMix"] = "Custom boats",
            ["CustomMixHelp"] = "Off: the ship carries its normal boats. On: choose the boats for this mission.",
            ["AddHelp"] = "Add one",
            ["RemoveHelp"] = "Remove one",
            ["RemoveAll"] = "Remove all",
            ["SpaceEach"] = "takes {0} places each",

            // only the simple window
            ["Aboard"] = "On board",
            ["Ready"] = "ready",
            ["Servicing"] = "in service",
            ["Launch"] = "Launch",
            ["All"] = "All",
            ["CallBack"] = "Call back",
            ["Nothing"] = "Nothing in progress."
        };

        private static string loadedLanguage;
        private static IniHandler translation;

        public static string Get(string key)
        {
            string language = Singleton<LanguageResourceHandler>.Instance.Language;
            if (language != loadedLanguage)
            {
                loadedLanguage = language;
                try { translation = LocalizationLoader.OpenVirtualLocalizationFile("language_" + language, "boat_deck", "boat_deck"); }
                catch (Exception) { translation = null; }               // no translation: use English
            }
            string english = English.TryGetValue(key, out var text) ? text : key;
            return translation == null ? english : translation.readValue("BoatDeck", key, english, false);
        }
    }
}
