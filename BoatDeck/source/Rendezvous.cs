using System.Collections.Generic;
using HarmonyLib;
using SeaPower;

namespace BoatDeck
{
    // While a boat steers for its ship, the game's collision avoidance would turn it away each time it comes alongside,
    // over and over. So for that time a returning boat does not avoid its own ship or the other boats returning to it,
    // and the ship does not avoid them. Everything else is still avoided as usual. Turned off with RendezvousAvoidance=True.
    public partial class Deck
    {
        /// <summary>Every boat that is steered to a ship now, and the deck it returns to.</summary>
        internal static readonly Dictionary<ObjectBase, Deck> Steered = new Dictionary<ObjectBase, Deck>();

        /// <summary>True when the game should not make this unit avoid the other one, because of a rendezvous.</summary>
        internal static bool IgnoresForRendezvous(ObjectBase unit, ObjectBase other)
        {
            if (unit == null || other == null) return false;
            if (Steered.TryGetValue(unit, out var deck) && !deck.RendezvousAvoidance)
                return other == deck.Ship || (Steered.TryGetValue(other, out var otherDeck) && otherDeck == deck);
            if (Steered.TryGetValue(other, out deck) && !deck.RendezvousAvoidance)
                return unit == deck.Ship;
            return false;
        }

        /// <summary>Clears what a unit avoids when it is only its rendezvous partner.</summary>
        internal static void ClearRendezvousAvoidance(ObjectBase unit)
        {
            var avoidance = unit?.CollisionAvoidance;
            if (avoidance != null && IgnoresForRendezvous(unit, avoidance.UnitToAvoid)) avoidance.UnitToAvoid = null;
        }
    }

    /// <summary>After the game has worked out what every unit avoids.</summary>
    [HarmonyPatch(typeof(CollisionAvoidanceJobScheduler), nameof(CollisionAvoidanceJobScheduler.Complete))]
    internal static class AvoidanceJobPatch
    {
        private static void Postfix()
        {
            if (Deck.Steered.Count == 0) return;
            foreach (var pair in Deck.Steered)
            {
                Deck.ClearRendezvousAvoidance(pair.Key);
                Deck.ClearRendezvousAvoidance(pair.Value.Ship);
            }
        }
    }

    /// <summary>The game's other way of working out what a unit avoids.</summary>
    [HarmonyPatch(typeof(ObjectCollisionAvoidance), nameof(ObjectCollisionAvoidance.CheckCollisionAvoidance))]
    internal static class AvoidanceCheckPatch
    {
        private static void Postfix(ObjectCollisionAvoidance __instance)
        {
            if (Deck.Steered.Count > 0) Deck.ClearRendezvousAvoidance(__instance.ParentObjectBase);
        }
    }
}
