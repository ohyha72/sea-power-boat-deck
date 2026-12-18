// Boat Deck for Sea Power: launch and recover boats and submarines from ships.
//
// Ships opt in with a [BoatDeck] section in their ship file; see README.md. No ship or mod is named in this code.
//
// Where to find things:
//   Plugin.cs           start of the mod, log messages
//   Api.cs              for other code mods
//   BoatType.cs         the data: boat types, loads and jobs
//   Deck.cs             the boat deck of one ship: orders, launching, recovering, launch points
//   StowedBoats.cs      the boats that can be seen on the ship model
//   Animations.cs       plays the ship's animations
//   Rendezvous.cs       no collision avoidance between a returning boat and its ship
//   WellDeckFlooding.cs optional link to the mod Euromod Well Deck: floods the dock for well-deck craft
//   DeckReader.cs       reads a deck from the ship file
//   DropTankBoats.cs    ships that carry boats as drop tanks
//   DeckSaving.cs       saved games and mission files
//   DeckRunner.cs       runs all decks
//   SimpleWindow.cs     a window of our own, only used if the tab cannot be
//   StatusTab.cs/.xaml  the tab in the Unit Status window
//   EditorPanel.cs/.xaml  the window in the mission editor
//   Interface.cs        small things the two windows share
//   ContextMenu.cs      the entry in the right-click menu
//   Texts.cs            all texts
using System;
using System.Collections.Generic;
using AnchorChain;
using HarmonyLib;
using UnityEngine;

namespace BoatDeck
{
    [ACPlugin("boatdeck.core", "Boat Deck", Version, null, null)]
    public class Plugin : IAnchorChainMod
    {
        private const string Version = "1.5.0";

        private static readonly Type[] Patches =
        {
            typeof(SavePatch), typeof(LoadPatch),
            typeof(ContextMenuPatch), typeof(StatusViewPatch),
            typeof(EditorReadPatch), typeof(EditorReplacePatch), typeof(EditorSavePatch),
            typeof(AvoidanceJobPatch), typeof(AvoidanceCheckPatch)
        };

        /// <summary>Called by the mod loader when the game starts.</summary>
        public void TriggerEntryPoint()
        {
            // each patch on its own: if a game update breaks one, the others still work
            foreach (var patch in Patches)
            {
                try { new Harmony("boatdeck.core." + patch.Name).CreateClassProcessor(patch).Patch(); }
                catch (Exception e) { Report.Error("could not install " + patch.Name, e); }
            }

            var runner = new GameObject("BoatDeck") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(runner);
            runner.AddComponent<DeckRunner>();
            Debug.Log("[BoatDeck] " + Version + " loaded");
        }
    }

    /// <summary>Writes to the game's log. Each message is written only once.</summary>
    internal static class Report
    {
        private static readonly HashSet<string> AlreadyWritten = new HashSet<string>();

        public static void Info(string text)
        {
            if (AlreadyWritten.Add(text)) Debug.Log("[BoatDeck] " + text);
        }

        public static void Warn(string text)
        {
            if (AlreadyWritten.Add(text)) Debug.LogWarning("[BoatDeck] " + text);
        }

        public static void Error(string text, Exception e)
        {
            if (AlreadyWritten.Add(text + e.GetType() + e.Message)) Debug.LogError("[BoatDeck] " + text + ": " + e);
        }
    }
}
