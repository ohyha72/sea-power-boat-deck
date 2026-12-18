using System;
using HarmonyLib;
using SeaPower;
using SeapowerUI.ViewModels;

namespace BoatDeck
{
    /// <summary>Adds "Boat Deck" to the right-click menu of ships that have one.</summary>
    [HarmonyPatch(typeof(ObjectBaseViewModel), nameof(ObjectBaseViewModel.GetContextMenuItems))]
    internal static class ContextMenuPatch
    {
        private static void Postfix(ObjectBaseViewModel __instance, TrulyObservableCollection<ContextMenuItem> __result)
        {
            try
            {
                var ship = __instance?._objectBase;
                if (__result == null || ship == null || !ship.AcceptsOrdersFromPlayer || Deck.Of(ship) == null) return;

                var open = new DelegateCommand((object _) => DeckRunner.Later(() => SelectAndOpen(ship)));
                __result.Add(new ContextMenuItem(Texts.Get("Title"), (TrulyObservableCollection<ContextMenuItem>)null, open));
            }
            catch (Exception e) { Report.Error("context menu", e); }
        }

        private static void SelectAndOpen(ObjectBase ship)
        {
            if (!ReferenceEquals(Singleton<RenderPosition>.Instance.getSelectedObject(), ship)) Singleton<ObjectsManager>.Instance.setActiveObject(ship);
            DeckRunner.Open(ship);
        }
    }
}
