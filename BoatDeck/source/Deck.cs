using System;
using System.Collections.Generic;
using System.Linq;
using SeaPower;
using UnityEngine;

namespace BoatDeck
{
    /// <summary>
    /// The boat deck of one ship. Parts of this class are in DeckReader.cs, DropTankBoats.cs, DeckSaving.cs, StowedBoats.cs
    /// and Rendezvous.cs. A boat that is called back is steered to the ship by the "rendezvous" part further down.
    /// </summary>
    /// <remarks>
    /// A launch counts down its launch time. Its animations play in the last seconds of that time; when they have
    /// ended, the boat appears. A recovery counts down while the boat waits beside the ship; when its animations
    /// begin, the boat is taken out of the water.
    /// </remarks>
    public partial class Deck
    {
        // the game's own scale: lengths in model units
        internal const float Metre = 0.0148809375f, NauticalMile = 27.559496f;

        /// <summary>Rounding errors must not cost a place on the deck.</summary>
        internal const float Tolerance = 0.001f;

        /// <summary>How many random places in a launch area are tried before a launch waits.</summary>
        private const int TriesPerArea = 16;


        private struct LaunchPoint
        {
            public Vector3 Position;
            public float Heading;

            /// <summary>Width and length in metres of the area around the point where boats may appear; zero for the point itself.</summary>
            public Vector2 Area;

            public string LaunchAnimation, RecoveryAnimation;
        }

        /// <summary>All decks of the running mission.</summary>
        private static readonly Dictionary<ObjectBase, Deck> All = new Dictionary<ObjectBase, Deck>();
        private static double lastTick;

        public ObjectBase Ship { get; private set; }
        public List<BoatType> Boats { get; } = new List<BoatType>();
        public List<Job> Jobs { get; } = new List<Job>();

        /// <summary>Highest ship speed for launching and recovering, in knots.</summary>
        public float MaxSpeed { get; private set; } = 10f;

        /// <summary>In nautical miles.</summary>
        public float RecoveryRange { get; private set; } = 0.3f;

        /// <summary>True when boats that are called back steer themselves to the ship (key Rendezvous).</summary>
        public bool Rendezvous { get; private set; } = true;

        /// <summary>
        /// Metres from its meeting point within which a boat is alongside (key AlongsideDistance). Boats lifted aboard by an
        /// animation must be this close; within three times this distance they match the ship's speed.
        /// </summary>
        public float AlongsideDistance { get; private set; } = 60f;

        /// <summary>
        /// False (the default): while a boat steers for the ship, neither avoids the other, nor the boat other boats returning
        /// to the same ship, as the game's collision avoidance would keep turning it away (key RendezvousAvoidance).
        /// </summary>
        public bool RendezvousAvoidance { get; private set; }

        /// <summary>Highest speed of boats steering for the ship, in knots; 0 for their own top speed (key RendezvousSpeed).</summary>
        public float RendezvousSpeed { get; private set; }
        public bool CanRecover { get; private set; } = true;

        /// <summary>True for ships without a boat deck section that carry boats as drop-tank stores.</summary>
        public bool FromStores { get; private set; }

        /// <summary>Deck space for all boats together.</summary>
        public float Space { get; private set; }

        /// <summary>Text key of the last problem, or null.</summary>
        internal string Message;

        /// <summary>How many jobs are worked on at once.</summary>
        internal int SimultaneousJobs { get; private set; } = 1;

        private readonly List<LaunchPoint> launchPoints = new List<LaunchPoint>();
        private int launchTelegraph = 1;
        private bool replaceStores;

        private ShipAnimations animations;
        private string openAnimation, closeAnimation;
        private bool isOpen;
        private float idleSeconds;

        /// <summary>Boats that were called back, and where the ship was when they got the order.</summary>
        private readonly Dictionary<ObjectBase, Vector3> returning = new Dictionary<ObjectBase, Vector3>();

        /// <summary>Where each boat that is steered to the ship was last sent.</summary>
        private readonly Dictionary<ObjectBase, Vector3> steeredTo = new Dictionary<ObjectBase, Vector3>();
        private float secondsToNextCheck;

        /// <summary>The deck of a ship, or null when it has none.</summary>
        public static Deck Of(ObjectBase ship)
        {
            if (ship == null || ship.IsDestroyed || ship.IsDespawned || ship._obp == null) return null;
            if (!(ship is Vessel || ship is Submarine)) return null;

            if (All.TryGetValue(ship, out var deck))
            {
                if (deck.FromStores) deck.ReadDropTanks();
                return deck;
            }

            try { deck = FromShipFile(ship) ?? FromDropTanks(ship); }
            catch (Exception e) { Report.Error("could not read the boat deck of " + ship.getObjectIniName(), e); }

            if (deck != null) All[ship] = deck;
            return deck;
        }

        // ------------------------------------------------------------ orders

        public bool QueueLaunch(BoatType type) => QueueLaunch(type, type?.Load);

        public bool QueueLaunch(BoatType type, Load load)
        {
            if (!Boats.Contains(type) || !type.Loads.Contains(load) || type.Ready <= 0) return false;

            type.Ready--;
            var job = new Job { Kind = JobKind.Launch, Boat = type, Load = load, Point = TakeLaunchPoint(type) };
            AddJob(job, type.LaunchTime);
            return true;
        }

        public bool QueueRecovery(ObjectBase boat)
        {
            var type = TypeOf(boat);
            if (!CanRecover || type == null || !Room(type) || HasJobFor(boat)) return false;

            var job = new Job { Kind = JobKind.Recover, Boat = type, Unit = boat, UnitName = boat.getName(), Point = TakeLaunchPoint(type) };
            job.Place = PlaceToRecoverTo(type);             // kept free for this boat from now on
            if (job.Place >= 0) type.Animated.Add(job.Place);
            AddJob(job, type.RecoveryTime);
            return true;
        }

        /// <summary>The job takes at least as long as its animations.</summary>
        private void AddJob(Job job, float seconds)
        {
            job.AnimationSeconds = LongestAnimation(job);
            seconds = Mathf.Max(seconds, job.AnimationSeconds);
            job.SecondsLeft = seconds;
            job.SecondsTotal = Mathf.Max(0.01f, seconds);
            Jobs.Add(job);
            Message = null;
            KeepDockFlooded();                              // at once, so the dock floods during the launch time
        }

        /// <summary>Does nothing once the job's animations have begun.</summary>
        public void Cancel(Job job)
        {
            if (!job.CanCancel || !Jobs.Remove(job)) return;
            if (job.Kind == JobKind.Launch) job.Boat.Ready++;
            else ReleasePlace(job);
        }

        /// <summary>For a recovery that ends before its boat is aboard.</summary>
        private static void ReleasePlace(Job job)
        {
            if (job.Place >= 0) job.Boat.Animated.Remove(job.Place);
            job.Place = -1;
        }

        /// <summary>Calls a boat back and recovers it once it is close enough.</summary>
        public bool Return(ObjectBase boat)
        {
            if (!CanRecover || TypeOf(boat) == null || HasJobFor(boat)) return false;
            if (Distance(boat) <= RecoveryRange && QueueRecovery(boat)) return true;

            returning[boat] = Ship.transform.position;
            Api.RaiseCalledBack(Ship, boat);
            FollowReturningBoats();                         // starts steering it to the ship at once
            if (!Rendezvous) CallBack(boat);               // the old way: sent once to the launch point
            return true;
        }

        public void CancelReturn(ObjectBase boat)
        {
            returning.Remove(boat);
            StopSteering(boat);
        }

        private void StopSteering(ObjectBase boat)
        {
            steeredTo.Remove(boat);
            if (boat != null && Steered.TryGetValue(boat, out var deck) && deck == this) Steered.Remove(boat);
        }

        /// <summary>Sends a boat to a launch point beside the ship's present position.</summary>
        public void CallBack(ObjectBase boat)
        {
            var type = TypeOf(boat);
            if (type != null) SendTo(boat, WorldPosition(PointOf(PeekLaunchPoint(type), type), Vector3.zero));
        }

        private static void SendTo(ObjectBase boat, Vector3 position)
        {
            var destination = ToGeoPosition(position);
            destination._height = boat._geoPosition._height;
            boat.RemoveWaypoints();
            boat.setWaypointTask(destination, "BoatDeck");
        }

        // ------------------------------------------------------------ questions

        /// <summary>Boats of this type on board, including the one being launched and places kept for recoveries.</summary>
        public int Aboard(BoatType type) => type.Ready + type.Servicing.Count + Jobs.Count(job => job.Boat == type);

        /// <summary>Deck space in use.</summary>
        public float Used => Boats.Sum(type => Aboard(type) * type.Space);

        /// <summary>True when one more boat of this type fits.</summary>
        public bool Room(BoatType type) => Aboard(type) < type.Max && Used + type.Space <= Space + Tolerance;

        public bool IsReturning(ObjectBase boat) => boat != null && returning.ContainsKey(boat);

        internal IEnumerable<ObjectBase> Returning => returning.Keys;

        internal bool HasJobFor(ObjectBase boat) => Jobs.Any(job => job.Unit == boat);

        /// <summary>The place on this deck a unit belongs to, or null.</summary>
        public BoatType TypeOf(ObjectBase boat)
        {
            if (boat == null || boat == Ship || boat.IsDestroyed || boat.IsDespawned) return null;
            if (boat.Compartments != null && boat.Compartments._isSinking) return null;
            if (boat._taskforce != Ship._taskforce) return null;

            string file = boat.getObjectIniName();
            return Boats.FirstOrDefault(type => type.IsMadeFrom(file));
        }

        /// <summary>Own boats in the water that fit this deck, nearest first.</summary>
        public List<ObjectBase> AtSea() =>
            Singleton<ObjectsManager>.Instance._listOfAllUnits.Where(unit => TypeOf(unit) != null).OrderBy(Distance).ToList();

        /// <summary>In nautical miles.</summary>
        public float Distance(ObjectBase unit) => FlatDistance(unit.transform.position, Ship.transform.position) / NauticalMile;

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            var difference = a - b;
            difference.y = 0;
            return difference.magnitude;
        }

        // ------------------------------------------------------------ work, called every frame

        internal static void TickAll()
        {
            double now = GameTime.missionElapsedTime;
            float seconds = (float)(now - lastTick);
            lastTick = now;

            foreach (var gone in All.Keys.Where(ship => ship == null || ship.IsDestroyed || ship.IsDespawned).ToList()) All.Remove(gone);
            ForgetSavedDecksOfMissingShips();
            foreach (var gone in Steered.Where(pair => !All.ContainsKey(pair.Value.Ship) || pair.Key == null || pair.Key.IsDespawned || pair.Key.IsDestroyed).Select(pair => pair.Key).ToList())
                Steered.Remove(gone);

            bool pausedOrOtherMission = seconds <= 0 || seconds > 600;
            if (pausedOrOtherMission) return;

            foreach (var deck in All.Values.ToList())
            {
                try { deck.Tick(seconds); }
                catch (Exception e) { Report.Error("deck of " + deck.Ship.getObjectIniName(), e); }
            }
        }

        /// <summary>Called when no mission is running.</summary>
        internal static void ForgetAll()
        {
            All.Clear();
            Steered.Clear();
        }

        private void Tick(float seconds)
        {
            animations?.Update();

            secondsToNextCheck -= Time.unscaledDeltaTime;
            bool checkNow = secondsToNextCheck <= 0;        // things that are too slow for every frame
            if (checkNow)
            {
                secondsToNextCheck = 0.5f;
                FollowReturningBoats();
                KeepDockFlooded();                          // WellDeckFlooding.cs
                if (FromStores) ReadDropTanks();
                else
                {
                    if (replaceStores) RemoveDropTanks();
                    ShowStowedBoats();
                }
            }

            ServiceBoats(seconds);
            OpenOrCloseDock(seconds);
            foreach (var job in Jobs.Take(SimultaneousJobs).ToList()) WorkOn(job, seconds, checkNow);
        }

        private void ServiceBoats(float seconds)
        {
            foreach (var type in Boats)
                for (int i = type.Servicing.Count - 1; i >= 0; i--)
                {
                    type.Servicing[i] -= seconds;
                    if (type.Servicing[i] > 0) continue;
                    type.Servicing.RemoveAt(i);
                    type.Ready++;
                }
        }

        private void OpenOrCloseDock(float seconds)
        {
            if (Jobs.Count > 0)
            {
                idleSeconds = 0;
                if (!isOpen && !EuromodPlays(openAnimation)) animations?.Play(openAnimation);
                isOpen = true;
            }
            else if (isOpen && returning.Count == 0)
            {
                idleSeconds += seconds;
                if (idleSeconds <= 20f) return;
                if (!EuromodPlays(closeAnimation)) animations?.Play(closeAnimation);   // the player pumps out the dock
                isOpen = false;
            }
        }

        private void WorkOn(Job job, float seconds, bool checkNow)
        {
            if (job.IsAnimating)
            {
                job.SecondsLeft = Mathf.Max(0, job.SecondsLeft - seconds);
                if (!job.Animations.Any(ShipAnimations.IsPlaying)) Finish(job);
                return;
            }

            if (checkNow) job.Waiting = ReasonToWait(job);
            if (job.Waiting == "Lost")
            {
                Jobs.Remove(job);
                ReleasePlace(job);
                return;
            }
            if (job.Waiting != null) return;

            job.SecondsLeft -= seconds;
            if (job.SecondsLeft > job.AnimationSeconds) return;

            job.Waiting = ReasonToWait(job);                // the last check may be half a second old
            if (job.Waiting != null) { job.SecondsLeft = job.AnimationSeconds + 0.01f; return; }

            if (job.Kind == JobKind.Launch) StartLaunch(job);
            else if (!StartRecovery(job)) return;
            if (!job.Animations.Any(ShipAnimations.IsPlaying)) Finish(job);
        }

        private void Finish(Job job)
        {
            Jobs.Remove(job);
            if (job.Kind == JobKind.Launch) FinishLaunch(job);
            else FinishRecovery(job);
        }

        /// <summary>Text key of the reason why a job cannot go on now, or null.</summary>
        private string ReasonToWait(Job job)
        {
            if (Ship.Compartments != null && Ship.Compartments._isSinking) return "ShipSinking";
            if (job.Kind == JobKind.Recover && TypeOf(job.Unit) == null) return "Lost";
            if (Mathf.Abs(Ship._velocityInKnots) > MaxSpeed) return "TooFast";
            if (job.Kind == JobKind.Recover)
            {
                if (Distance(job.Unit) > RecoveryRange) return "OutOfRange";
                return IsAlongside(job) ? null : "Alongside";
            }

            if (!FindSpawnPlace(job)) return "NotClear";
            float depthNeeded = (job.Boat.IsSubmarine ? 20f : 2f) * Metre;
            if (TerrainUtils.GetHeightAt(ToGeoPosition(job.SpawnPosition.Value)) > -depthNeeded) return "TooShallow";
            return null;
        }

        /// <summary>True when no other ship is where the boat would appear.</summary>
        private bool IsClear(Vector3 position, BoatType type)
        {
            foreach (var unit in Singleton<ObjectsManager>.Instance._listOfAllUnits)
            {
                if (unit == null || unit == Ship || !(unit is Vessel || unit is Submarine)) continue;
                float unitLength = unit._obp?._length ?? 0f;
                float spaceNeeded = (unitLength / 2 + type.Length / 2 + 4f) * Metre;
                if (FlatDistance(unit.transform.position, position) < spaceNeeded) return false;
            }
            return true;
        }

        // ------------------------------------------------------------ rendezvous
        //
        // A boat that is called back steers itself to the ship: it aims where its meeting point on the ship will be when
        // it gets there, runs at full speed while far away and matches the ship's speed as it closes, so that it ends up
        // keeping station alongside until it is taken aboard. The meeting point is where the recovery animation picks the
        // boat up, or else the launch point of its type.

        /// <summary>Steers every boat that is called back or waiting to be recovered. Called twice a second.</summary>
        private void FollowReturningBoats()
        {
            foreach (var boat in returning.Keys.ToList())
            {
                if (TypeOf(boat) == null) { returning.Remove(boat); StopSteering(boat); continue; }
                if (Distance(boat) <= RecoveryRange && QueueRecovery(boat)) { returning.Remove(boat); continue; }
                Steer(boat, MeetingPointOf(boat).Value);
            }
            foreach (var job in Jobs.Where(job => job.Kind == JobKind.Recover && !job.IsAnimating && TypeOf(job.Unit) != null).ToList())
                Steer(job.Unit, MeetingPointOf(job.Unit).Value);
            foreach (var gone in steeredTo.Keys.Where(boat => !returning.ContainsKey(boat) && !HasJobFor(boat)).ToList())
                StopSteering(gone);
        }

        /// <summary>
        /// Where a boat of this deck meets the ship to be taken aboard now, in the world at the waterline; null when it does
        /// not belong here. Another mod may move it with Api.MeetingPoint.
        /// </summary>
        public Vector3? MeetingPointOf(ObjectBase boat)
        {
            var type = TypeOf(boat);
            if (type == null) return null;
            var job = Jobs.FirstOrDefault(j => j.Unit == boat && j.Kind == JobKind.Recover);
            var position = job != null ? MeetingPoint(type, job.Place, job.Point) : MeetingPoint(type, PlaceToRecoverTo(type), PeekLaunchPoint(type));
            var hook = Api.MeetingPoint;
            if (hook != null) position = Api.Ask(() => hook(Ship, boat, position), null) ?? position;
            position.y = 0;
            return position;
        }

        /// <summary>Boat Deck's own meeting point: where the recovery animation picks the boat up, else BoatN_MeetingPoint, else the launch point.</summary>
        private Vector3 MeetingPoint(BoatType type, int place, int launchPoint)
        {
            var animation = animations?.Find(AnimationFor(type.RecoveryAnimations, type, place));
            Vector3 position;
            if (StartOf(animation, type, place, out var start)) position = start;
            else if (type.MeetingPoint.HasValue) position = Ship.transform.TransformPoint(type.MeetingPoint.Value);
            else position = WorldPosition(PointOf(launchPoint, type), Vector3.zero);
            position.y = 0;
            return position;
        }

        /// <summary>A boat lifted aboard by an animation must be close to where the animation begins.</summary>
        private bool IsAlongside(Job job)
        {
            var animation = animations?.Find(AnimationFor(job.Boat.RecoveryAnimations, job.Boat, job.Place));
            bool needsToBeAlongside = animation != null || !string.IsNullOrEmpty(PointOf(job.Point, job.Boat).RecoveryAnimation);
            if (!needsToBeAlongside) return true;          // recovered anywhere within range
            return FlatDistance(job.Unit.transform.position, MeetingPoint(job.Boat, job.Place, job.Point)) <= AlongsideDistance * Metre;
        }

        private void Steer(ObjectBase boat, Vector3 meetingPoint)
        {
            Steered[boat] = this;                           // see Rendezvous.cs: no collision avoidance with its own ship
            var hook = Api.SteerBoat;
            if (hook != null && Api.Ask(() => hook(Ship, boat, meetingPoint), false)) return;
            if (!Rendezvous) return;

            const float KnotsToUnits = NauticalMile / 3600f;           // knots to model units per second
            var shipDirection = Ship.transform.forward;
            shipDirection.y = 0;
            shipDirection.Normalize();
            float shipKnots = Ship._velocityInKnots;
            float topKnots = RendezvousSpeed > 0 ? Mathf.Min(RendezvousSpeed, TopSpeed(boat)) : TopSpeed(boat);

            var boatPosition = boat.transform.position;
            boatPosition.y = 0;
            var offset = meetingPoint - boatPosition;
            float metres = offset.magnitude / Metre;
            float metresAhead = Vector3.Dot(offset, shipDirection) / Metre;   // how far the meeting point is ahead of the boat

            Vector3 aim;
            float knots;
            if (metres > 3 * AlongsideDistance)
            {
                // far away: lead the ship by the time it takes to get there
                float closingKnots = Mathf.Max(2f, topKnots - Mathf.Abs(shipKnots));
                float seconds = Mathf.Min(offset.magnitude / (closingKnots * KnotsToUnits), 1800f);
                aim = meetingPoint + shipDirection * (shipKnots * KnotsToUnits * seconds);
                knots = topKnots;
            }
            else
            {
                // close: follow a line ahead of the meeting point and make up the distance along the ship
                aim = meetingPoint + shipDirection * (Mathf.Sign(shipKnots == 0 ? 1 : shipKnots) * 150f * Metre);
                if (Mathf.Abs(shipKnots) < 0.5f) aim = meetingPoint;
                knots = Mathf.Clamp(shipKnots + 0.06f * (Mathf.Abs(shipKnots) < 0.5f ? metres : metresAhead), 0.5f, topKnots);
            }

            aim.y = 0;
            float resendMetres = Mathf.Max(20f, metres / 10f);
            if (!steeredTo.TryGetValue(boat, out var last) || FlatDistance(last, aim) > resendMetres * Metre)
            {
                steeredTo[boat] = aim;
                SendTo(boat, aim);
            }
            if (Mathf.Abs(boat.Speed.CommandSpeedInKnots - knots) > 0.3f || boat.Speed.Kind != SpeedKind.Constant)
                boat.SetSpeedCommand(SpeedRequest.Knots(knots));
        }

        /// <summary>The highest telegraph speed of a boat, in knots.</summary>
        private static float TopSpeed(ObjectBase boat)
        {
            float[] speeds = (boat as Vessel)?.VP?._telegraphVelocities;
            if (speeds != null && speeds.Length > 1) return Mathf.Max(3f, speeds.Max());
            return 12f;
        }

        /// <summary>Where the main part of a place is at the start of an animation. The part is put back afterwards.</summary>
        private bool StartOf(ObjectCodeAnimation animation, BoatType type, int place, out Vector3 position)
        {
            position = Vector3.zero;
            var part = MainPartOf(type, place);
            if (animation == null || part == null || animation.isPlaying()) return false;

            var restPosition = part.transform.localPosition;
            var restRotation = part.transform.localRotation;
            animation.setClosedState();
            position = part.transform.position;
            part.transform.localPosition = restPosition;
            part.transform.localRotation = restRotation;
            return true;
        }

        // ------------------------------------------------------------ animations

        /// <summary>Seconds of the longest animation the job may play.</summary>
        private float LongestAnimation(Job job)
        {
            if (animations == null) return 0f;
            bool launch = job.Kind == JobKind.Launch;
            var point = PointOf(job.Point, job.Boat);
            var names = new List<string> { launch ? point.LaunchAnimation : point.RecoveryAnimation };
            names.AddRange(launch ? job.Boat.LaunchAnimations : job.Boat.RecoveryAnimations);
            return names.Select(animations.Duration).DefaultIfEmpty(0f).Max();
        }

        private void PlayFor(Job job, string pointAnimation, string[] placeAnimations)
        {
            if (animations == null) return;
            var forPoint = animations.Play(pointAnimation);
            if (forPoint != null) job.Animations.Add(forPoint);

            string placeAnimation = AnimationFor(placeAnimations, job.Boat, job.Place);
            job.PlaceAnimation = animations.Play(placeAnimation);
            if (job.PlaceAnimation != null && job.PlaceAnimation != forPoint) job.Animations.Add(job.PlaceAnimation);

            bool launch = job.Kind == JobKind.Launch;
            if (forPoint != null) Api.RaiseAnimationStarted(launch, Ship, launch ? null : job.Unit, pointAnimation);
            if (job.PlaceAnimation != null) Api.RaiseAnimationStarted(launch, Ship, launch ? null : job.Unit, placeAnimation);
        }

        // ------------------------------------------------------------ launching

        private void StartLaunch(Job job)
        {
            job.IsAnimating = true;
            job.Place = PlaceToLaunchFrom(job.Boat);
            if (job.Place >= 0) job.Boat.Animated.Add(job.Place);
            PlayFor(job, PointOf(job.Point, job.Boat).LaunchAnimation, job.Boat.LaunchAnimations);
            ShowStowedBoats();
        }

        private void FinishLaunch(Job job)
        {
            var type = job.Boat;
            ObjectBase boat = null;
            try
            {
                var part = MainPartOf(type, job.Place);
                if (job.PlaceAnimation != null && part != null) boat = CreateBoat(type, job.Load, CentreOf(part), part.transform.eulerAngles.y + type.SpawnHeading);
                else if (job.SpawnPosition.HasValue || FindSpawnPlace(job)) boat = CreateBoat(type, job.Load, job.SpawnPosition.Value, job.SpawnHeading);
            }
            catch (Exception e) { Report.Error("could not launch " + job.Load.File, e); }

            job.PlaceAnimation?.setClosedState();           // the stowed boat goes back, hidden or not
            if (job.Place >= 0)
            {
                type.Animated.Remove(job.Place);
                if (boat != null) type.Filled[job.Place] = false;
            }

            if (boat == null)
            {
                type.Ready++;
                Message = "LaunchFailed";
                ShowStowedBoats();
                return;
            }

            if (FromStores)
            {
                if (type.DropTanks.Count > 0) type.DropTanks[0].Remove();
                ReadDropTanks();
            }
            else ShowStowedBoats();

            MoveTroops(Ship, boat, job.Load.Troops);
            Api.RaiseLaunched(Ship, boat);
        }

        /// <summary>Finds where the boat will appear: at the end of its animation, or a free place at its launch point.</summary>
        private bool FindSpawnPlace(Job job)
        {
            job.SpawnPosition = null;
            var type = job.Boat;
            int place = job.IsAnimating ? job.Place : PlaceToLaunchFrom(type);
            var animation = animations?.Find(AnimationFor(type.LaunchAnimations, type, place));
            if (ShipAnimations.EndOf(animation, MainPartOf(type, place), CentreOf, out var end, out float heading))
            {
                end.y = 0;
                if (!IsClear(end, type)) return false;
                job.SpawnPosition = end;
                job.SpawnHeading = heading + type.SpawnHeading;
                return true;
            }

            var point = PointOf(job.Point, type);
            job.SpawnHeading = Mathf.Repeat(Ship.transform.eulerAngles.y + point.Heading, 360f);
            for (int i = 0; i < TriesPerArea; i++)
            {
                var offset = Vector3.zero;                  // the point itself first
                if (i > 0 && point.Area != Vector2.zero)
                    offset = new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f) * point.Area.x, 0, UnityEngine.Random.Range(-0.5f, 0.5f) * point.Area.y) * Metre;
                else if (i > 0) break;

                var position = WorldPosition(point, offset);
                if (!IsClear(position, type)) continue;
                job.SpawnPosition = position;
                return true;
            }
            return false;
        }

        private ObjectBase CreateBoat(BoatType type, Load load, Vector3 position, float yaw)
        {
            position.y = type.IsSubmarine ? -10f * Metre : 0f;
            var geoPosition = ToGeoPosition(position);
            var heading = new Vector3(0, Utils.UnityYawToTrueHeading(Mathf.Repeat(yaw, 360f), geoPosition), 0);

            var objects = Singleton<ObjectsManager>.Instance;
            var centre = Singleton<SceneCreator>.Instance.GeoCenterPosition;
            int number = objects._listOfAllObjects.Count + 1;
            string variant = FreeVariant(type);

            ObjectBase boat;
            if (type.IsSubmarine)
                boat = objects.createSubmarine(variant, load.Loadout, load.File, number, centre, geoPosition, launchTelegraph, heading, Ship._taskforce, "", true, Ship.Nation.Value);
            else
                boat = objects.createShip(variant, load.Loadout, load.File, number, centre, geoPosition, launchTelegraph, heading, Ship._taskforce, "", true, Ship.Nation.Value);
            if (boat == null) return null;

            boat.transform.position = position;
            boat._geoPosition = geoPosition;
            if (type.IsSubmarine) boat.DesiredAltitude.Value = position.y;
            if (Ship._crew != null) boat._crew = new Crew(Ship._crew.OverallSkill);
            return boat;
        }

        /// <summary>From a list of variants, the first one that has no boat in the water.</summary>
        private string FreeVariant(BoatType type)
        {
            var variants = SplitList(type.Variants, ',');
            var used = AtSea().Where(boat => TypeOf(boat) == type).Select(boat => boat._obp._objectVariantReference).ToList();
            return variants.FirstOrDefault(variant => !used.Contains(variant, StringComparer.OrdinalIgnoreCase)) ?? variants.FirstOrDefault() ?? "Default";
        }

        // ------------------------------------------------------------ launch points

        /// <summary>The launch points a type may use, as indexes into the list.</summary>
        private int[] LaunchPointsOf(BoatType type)
        {
            var own = type.LaunchPoints.Where(number => number >= 1 && number <= launchPoints.Count).Select(number => number - 1).ToArray();
            return own.Length > 0 ? own : Enumerable.Range(0, launchPoints.Count).ToArray();
        }

        /// <summary>The launch point for the next job of this type, taking turns. -1 for the default place astern.</summary>
        private int TakeLaunchPoint(BoatType type)
        {
            int point = PeekLaunchPoint(type);
            type.NextLaunchPoint++;
            return point;
        }

        private int PeekLaunchPoint(BoatType type)
        {
            var points = LaunchPointsOf(type);
            return points.Length == 0 ? -1 : points[type.NextLaunchPoint % points.Length];
        }

        private LaunchPoint PointOf(int index, BoatType type)
        {
            if (index >= 0 && index < launchPoints.Count) return launchPoints[index];

            float shipLength = Ship._obp._length > 0 ? Ship._obp._length : 100f;
            float behindTheStern = shipLength / 2 + type.Length / 2 + 8f;
            return new LaunchPoint { Position = new Vector3(0, 0, -behindTheStern * Metre), Heading = 180f };
        }

        /// <summary>A launch point, moved by an offset in the ship's directions, in the world at water level.</summary>
        private Vector3 WorldPosition(LaunchPoint point, Vector3 offset)
        {
            var position = Ship.transform.position + Quaternion.Euler(0, Ship.transform.eulerAngles.y, 0) * (point.Position + offset);
            position.y = 0;
            return position;
        }

        private static GeoPosition ToGeoPosition(Vector3 position) => Utils.worldPositionFromUnityToLongLat(position, Globals._currentCenterTile);

        // ------------------------------------------------------------ recovering

        /// <summary>Takes the boat out of the water. False when that failed and the job is over.</summary>
        private bool StartRecovery(Job job)
        {
            var boat = job.Unit;
            Api.RaiseRecovered(Ship, boat);
            try { boat.despawnObject(true); }
            catch (Exception e) { Report.Error("could not recover " + job.Boat.Id, e); }
            if (!boat.IsDespawned)
            {
                Jobs.Remove(job);
                ReleasePlace(job);
                Message = "RecoveryFailed";
                return false;
            }

            MoveTroops(boat, Ship, int.MaxValue);
            job.IsAnimating = true;
            if (job.Place >= 0) job.Boat.Filled[job.Place] = true;
            PlayFor(job, PointOf(job.Point, job.Boat).RecoveryAnimation, job.Boat.RecoveryAnimations);
            ShowStowedBoats();
            return true;
        }

        private void FinishRecovery(Job job)
        {
            var type = job.Boat;
            if (job.Place >= 0) type.Animated.Remove(job.Place);
            if (type.TurnaroundTime > 0) type.Servicing.Add(type.TurnaroundTime);
            else type.Ready++;
            ShowStowedBoats();
        }

        // ------------------------------------------------------------ troops

        /// <summary>Moves troops the mission has put aboard, in the same way as the game's own helicopter transport.</summary>
        private static void MoveTroops(ObjectBase from, ObjectBase to, int room)
        {
            foreach (var group in from.GroundCargoManifest.Where(entry => entry != null && entry.Personnel > 0).ToList())
            {
                int men = Math.Min(room, group.Personnel);
                if (men <= 0) break;
                room -= men;

                var sameGroup = to.GroundCargoManifest.FirstOrDefault(entry => entry != null && entry.GroundUnitId == group.GroundUnitId);
                if (sameGroup == null)
                {
                    sameGroup = new GroundCargoManifestEntry { GroundUnitId = group.GroundUnitId, DisplayName = group.DisplayName };
                    to.GroundCargoManifest.Add(sameGroup);
                }
                sameGroup.Personnel += men;
                to._obp.CurrentTransportedOnBoard.Value += men;

                group.Personnel -= men;
                from._obp.CurrentTransportedOnBoard.Value = Math.Max(0, from._obp.CurrentTransportedOnBoard.Value - men);
            }
            from.GroundCargoManifest.RemoveAll(entry => entry == null || entry.Personnel <= 0);
        }
    }
}
