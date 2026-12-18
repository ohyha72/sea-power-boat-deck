using System;
using System.Collections.Generic;
using System.Linq;
using SeaPower;
using UnityEngine;

namespace BoatDeck
{
    /// <summary>Something a boat can be launched with: a loadout of its ship file, or another ship file that shows the same boat with a cargo.</summary>
    public class Load
    {
        /// <summary>As written in the ship file; also used in saved games.</summary>
        public string Id { get; internal set; }
        public string Name { get; internal set; }
        public string File { get; internal set; }
        public string Loadout { get; internal set; }

        /// <summary>How many of the ship's troops board the boat.</summary>
        public int Troops { get; internal set; }
    }

    /// <summary>One kind of boat on a deck.</summary>
    public class BoatType
    {
        /// <summary>The boat's file name without .ini.</summary>
        public string Id { get; internal set; }
        public string Name { get; internal set; }
        public bool IsSubmarine { get; internal set; }

        /// <summary>How many the ship carries at the start of the mission.</summary>
        public int Capacity { get; internal set; }

        /// <summary>The most boats of this type the deck can hold.</summary>
        public int Max { get; internal set; }

        /// <summary>Deck space one boat needs.</summary>
        public float Space { get; internal set; } = 1f;

        /// <summary>Boats that can be launched now.</summary>
        public int Ready { get; internal set; }

        /// <summary>What it can carry. Never empty.</summary>
        public List<Load> Loads { get; } = new List<Load>();

        /// <summary>The load for the next launch.</summary>
        public Load Load { get; set; }

        /// <summary>Variant names separated by commas.</summary>
        internal string Variants = "Default";

        /// <summary>Times in seconds.</summary>
        internal float LaunchTime = 120f, RecoveryTime = 180f, TurnaroundTime = 600f;

        /// <summary>In metres.</summary>
        internal float Length = 10f;

        /// <summary>Numbers of the launch points it may use, counted from 1; empty for all.</summary>
        internal int[] LaunchPoints = new int[0];
        internal int NextLaunchPoint;

        /// <summary>Animations of the ship, one for each entry of Parts: they move a stowed boat into the water and back. Empty entries have none.</summary>
        internal string[] LaunchAnimations = new string[0], RecoveryAnimations = new string[0];

        /// <summary>The parts are only seen while they are moving, for boats that are out of sight when stowed, such as in a well deck.</summary>
        internal bool PartsOnlyWhileMoving;

        /// <summary>Degrees added to the heading of the part when the real boat appears.</summary>
        internal float SpawnHeading;

        /// <summary>The dock is flooded with the mod Euromod Well Deck before boats of this type leave or come back.</summary>
        internal bool FloodWellDeck;

        /// <summary>Where boats of this type meet the ship when called back, in the ship's model units; null for the launch point.</summary>
        internal Vector3? MeetingPoint;

        /// <summary>For each stowed boat, the submodels of the ship that show it.</summary>
        internal string[][] Parts = new string[0][];

        /// <summary>Submodels of the ship that show all stowed boats together.</summary>
        internal string[] FullParts = new string[0];

        /// <summary>For each entry of Parts, whether a boat is there. See StowedBoats.cs.</summary>
        internal bool[] Filled = new bool[0];

        /// <summary>Entries of Parts that are being animated by a job.</summary>
        internal readonly HashSet<int> Animated = new HashSet<int>();

        /// <summary>Seconds of service left, one entry per recovered boat.</summary>
        internal readonly List<float> Servicing = new List<float>();

        /// <summary>Only for ships that carry boats as drop tanks.</summary>
        internal readonly List<DropTankBoat> DropTanks = new List<DropTankBoat>();

        internal IEnumerable<string> AllParts => Parts.SelectMany(partsOfOneBoat => partsOfOneBoat).Concat(FullParts);

        public Load FindLoad(string id) => Loads.FirstOrDefault(load => load.Id.Equals(id?.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>True for units made from the file of this type or of one of its loads.</summary>
        internal bool IsMadeFrom(string file) =>
            Id.Equals(file, StringComparison.OrdinalIgnoreCase) || Loads.Any(load => load.File.Equals(file, StringComparison.OrdinalIgnoreCase));
    }

    public enum JobKind { Launch, Recover }

    /// <summary>A launch or recovery in the queue of a deck.</summary>
    public class Job
    {
        public JobKind Kind { get; internal set; }
        public BoatType Boat { get; internal set; }

        /// <summary>What the boat is launched with; null for a recovery.</summary>
        public Load Load { get; internal set; }

        /// <summary>The boat being recovered; null for a launch.</summary>
        public ObjectBase Unit { get; internal set; }

        /// <summary>The name of the boat to be recovered, kept for when it has left the world during the animation.</summary>
        public string UnitName { get; internal set; }

        public float SecondsLeft { get; internal set; }
        public float SecondsTotal { get; internal set; }

        /// <summary>Text key of the reason why the job is waiting, or null.</summary>
        public string Waiting { get; internal set; }

        /// <summary>False once its animations have begun: a boat half-way into the water cannot go back.</summary>
        public bool CanCancel => !IsAnimating;

        /// <summary>Index into the deck's launch points, or -1 for the default place astern.</summary>
        internal int Point = -1;

        /// <summary>Entry of the boat's Parts that this job animates, or -1.</summary>
        internal int Place = -1;

        /// <summary>The last seconds of the job, in which the animations play.</summary>
        internal float AnimationSeconds;
        internal bool IsAnimating;
        internal readonly List<ObjectCodeAnimation> Animations = new List<ObjectCodeAnimation>();

        /// <summary>The animation that brings the stowed boat into the water; the real boat appears where it ends.</summary>
        internal ObjectCodeAnimation PlaceAnimation;


        /// <summary>Where the boat appears, found by the last check.</summary>
        internal Vector3? SpawnPosition;
        internal float SpawnHeading;
    }
}
