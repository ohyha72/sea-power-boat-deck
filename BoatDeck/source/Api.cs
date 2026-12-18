using System;
using System.Linq;
using SeaPower;
using UnityEngine;

namespace BoatDeck
{
    /// <summary>For other code mods. Call from the main thread during a mission.</summary>
    public static class Api
    {
        /// <summary>(ship, boat) after a boat has been put in the water.</summary>
        public static event Action<ObjectBase, ObjectBase> BoatLaunched;

        /// <summary>(ship, boat) just before a recovered boat is taken out of the world.</summary>
        public static event Action<ObjectBase, ObjectBase> BoatRecovered;

        /// <summary>
        /// (ship, boat, animation name) when a launch animation starts. The boat is null, as the real boat is only put in the
        /// water when the animation ends. Use it to start sounds, effects or animations of your own.
        /// </summary>
        public static event Action<ObjectBase, ObjectBase, string> LaunchAnimationStarted;

        /// <summary>(ship, boat, animation name) when a recovery animation starts, just after the boat was taken aboard.</summary>
        public static event Action<ObjectBase, ObjectBase, string> RecoveryAnimationStarted;

        /// <summary>(ship, boat) when a boat is called back and starts to steer for the ship.</summary>
        public static event Action<ObjectBase, ObjectBase> BoatCalledBack;

        // ------------------------------------------------------------ rendezvous
        //
        // A boat that is called back steers itself to its meeting point on the ship. These hooks change that from code; the
        // deck keys Rendezvous, AlongsideDistance, RendezvousSpeed, RendezvousAvoidance and BoatN_MeetingPoint change it
        // from a ship's file.
        //
        // Each hook holds one function. So that several mods can use it, keep the one that was there and hand on to it
        // for ships that are not yours:
        //     var before = Api.MeetingPoint;
        //     Api.MeetingPoint = (ship, boat, point) => IsMine(ship) ? MyPoint(ship) : before?.Invoke(ship, boat, point);

        /// <summary>
        /// (ship, boat, Boat Deck's meeting point) gives where the boat should meet the ship, as a world position at the
        /// waterline, or null to keep Boat Deck's. Asked twice a second for every returning boat. See above for sharing it with other mods.
        /// </summary>
        public static Func<ObjectBase, ObjectBase, Vector3, Vector3?> MeetingPoint;

        /// <summary>
        /// (ship, boat, meeting point) steers a returning boat in place of Boat Deck: return true when your code has given
        /// the boat its orders, false to let Boat Deck do it. Called twice a second. See above for sharing it with other mods.
        /// </summary>
        public static Func<ObjectBase, ObjectBase, Vector3, bool> SteerBoat;

        /// <summary>True when the boat is on its way back to this ship, or waiting alongside to be taken aboard.</summary>
        public static bool IsReturning(ObjectBase ship, ObjectBase boat) => Deck.Of(ship)?.IsReturning(boat) ?? false;

        /// <summary>Stops a boat that was called back from steering for the ship. A recovery already queued is not cancelled.</summary>
        public static void StopReturning(ObjectBase ship, ObjectBase boat) => Deck.Of(ship)?.CancelReturn(boat);

        /// <summary>Where Boat Deck would have the boat meet the ship now, in the world, or null when it does not belong there.</summary>
        public static Vector3? GetMeetingPoint(ObjectBase ship, ObjectBase boat) => Deck.Of(ship)?.MeetingPointOf(boat);

        /// <summary>The ship's deck, or null when it has none.</summary>
        public static Deck GetDeck(ObjectBase ship) => Deck.Of(ship);

        /// <summary>Queues a launch. Returns false when no boat of this type is ready.</summary>
        public static bool Launch(ObjectBase ship, string boatId) => Launch(ship, boatId, null);

        /// <summary>Queues a launch with a load, named as in Boat1_Loads. Returns false when the load is unknown or no boat of this type is ready.</summary>
        public static bool Launch(ObjectBase ship, string boatId, string loadId)
        {
            var deck = Deck.Of(ship);
            var type = deck?.Boats.FirstOrDefault(b => b.Id.Equals(boatId, StringComparison.OrdinalIgnoreCase));
            if (type == null) return false;

            var load = string.IsNullOrEmpty(loadId) ? type.Load : type.FindLoad(loadId);
            return load != null && deck.QueueLaunch(type, load);
        }

        /// <summary>Queues a recovery. Returns false when the boat does not belong on this deck or there is no room.</summary>
        public static bool Recover(ObjectBase ship, ObjectBase boat) => Deck.Of(ship)?.QueueRecovery(boat) ?? false;

        /// <summary>Calls a boat back and recovers it when it arrives. Returns false when it does not belong on this deck.</summary>
        public static bool Return(ObjectBase ship, ObjectBase boat) => Deck.Of(ship)?.Return(boat) ?? false;

        internal static void RaiseLaunched(ObjectBase ship, ObjectBase boat) => Raise(BoatLaunched, ship, boat);
        internal static void RaiseCalledBack(ObjectBase ship, ObjectBase boat) => Raise(BoatCalledBack, ship, boat);

        internal static void RaiseAnimationStarted(bool launch, ObjectBase ship, ObjectBase boat, string animation)
        {
            var listeners = launch ? LaunchAnimationStarted : RecoveryAnimationStarted;
            if (listeners == null) return;
            foreach (Action<ObjectBase, ObjectBase, string> listener in listeners.GetInvocationList())
            {
                try { listener(ship, boat, animation); }
                catch (Exception e) { Report.Error("another mod's event handler failed", e); }
            }
        }

        /// <summary>Asks another mod's hook, and keeps going when it fails.</summary>
        internal static T Ask<T>(Func<T> hook, T otherwise)
        {
            try { return hook(); }
            catch (Exception e) { Report.Error("another mod's Boat Deck hook failed", e); return otherwise; }
        }
        internal static void RaiseRecovered(ObjectBase ship, ObjectBase boat) => Raise(BoatRecovered, ship, boat);

        /// <summary>Calls every listener, also when one of them fails.</summary>
        private static void Raise(Action<ObjectBase, ObjectBase> listeners, ObjectBase ship, ObjectBase boat)
        {
            if (listeners == null) return;
            foreach (Action<ObjectBase, ObjectBase> listener in listeners.GetInvocationList())
            {
                try { listener(ship, boat); }
                catch (Exception e) { Report.Error("another mod's event handler failed", e); }
            }
        }
    }
}
