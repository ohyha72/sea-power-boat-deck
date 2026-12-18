using System;
using System.Collections.Generic;
using System.Linq;
using SeaPower;
using SeapowerUI.ViewModels;
using UnityEngine;

namespace BoatDeck
{
    /// <summary>Runs all decks, every frame.</summary>
    internal partial class DeckRunner : MonoBehaviour
    {
        private static readonly List<Action> LaterActions = new List<Action>();
        private static ObjectBase shipToOpen;
        private static float openTimeout;

        private float secondsToNextScan;

        /// <summary>Opens the boat deck of a ship as soon as the interface is ready for it.</summary>
        public static void Open(ObjectBase ship)
        {
            shipToOpen = ship;
            openTimeout = 3f;
        }

        /// <summary>For orders from the game's interface that must not run while it is being updated.</summary>
        public static void Later(Action action) => LaterActions.Add(action);

        public static void Select(ObjectBase unit)
        {
            Singleton<ObjectsManager>.Instance.setActiveObject(unit);
            Singleton<RenderPosition>.Instance.switchToObject(unit, false);
        }

        private static bool MissionIsRunning =>
            Globals._mainGameViewModel != null && Singleton<ObjectsManager>.InstanceExists() && Singleton<RenderPosition>.InstanceExists();

        private void Update()
        {
            EditorPanel.Update();
            try
            {
                if (!MissionIsRunning)
                {
                    shipToOpen = null;
                    LaterActions.Clear();
                    Deck.ForgetAll();
                    CloseSimpleWindow();
                    return;
                }

                FindDecks();
                Deck.TickAll();
                RunLaterActions();

                StatusTab.Update();
                if (StatusTab.Works)
                {
                    CloseSimpleWindow();
                    OpenTab();
                }
                else UpdateSimpleWindow();
            }
            catch (Exception e)
            {
                Report.Error("window", e);
                KeepClicksFromMap(false);
            }
        }

        private static void OpenTab()
        {
            if (shipToOpen == null) return;
            openTimeout -= Time.unscaledDeltaTime;
            if (StatusTab.Open(shipToOpen) || openTimeout <= 0) shipToOpen = null;
        }

        /// <summary>Also finds ships that were never selected: their stowed boats must be shown and their drop tanks replaced.</summary>
        private void FindDecks()
        {
            secondsToNextScan -= Time.unscaledDeltaTime;
            if (secondsToNextScan > 0) return;
            secondsToNextScan = 2f;
            foreach (var unit in Singleton<ObjectsManager>.Instance._listOfAllUnits.ToArray())
                if ((unit is Vessel || unit is Submarine) && Deck.HasSection(unit)) Deck.Of(unit);
        }

        private static void RunLaterActions()
        {
            foreach (var action in LaterActions.ToArray())
            {
                LaterActions.Remove(action);
                action();
            }
        }
    }
}
