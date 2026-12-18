using System.Collections.Generic;
using SeaPower;
using UnityEngine;

namespace BoatDeck
{
    /// <summary>
    /// Plays animations of a ship from its animation files. The game only moves the animations of aircraft by itself
    /// (its flight deck moves its own), so a deck has to move the ones it starts.
    /// </summary>
    internal class ShipAnimations
    {
        private readonly ObjectBase ship;
        private readonly List<ObjectCodeAnimation> playing = new List<ObjectCodeAnimation>();

        public ShipAnimations(ObjectBase ship) => this.ship = ship;

        /// <summary>
        /// Adds the animations of more files (names without ".ini", from any mod's animations folder) to the ship, as if its
        /// own [Animations] section listed them. Then a mod adding boats to someone else's ship need not repeat that
        /// section, which differs between ships and versions. An animation the ship has already is kept.
        /// </summary>
        public void AddFiles(IEnumerable<string> files)
        {
            var obp = ship._obp;
            foreach (string file in files)
            {
                var definitions = AnimationLibrary.Get(file + ".ini");
                if (definitions == null) { Report.Warn(ship.getObjectIniName() + ": animation file " + file + ".ini not found"); continue; }
                foreach (var definition in definitions.Animations)
                {
                    if (!definition.SectionExists || obp._codeAnimations.ContainsKey(definition.Key)) continue;
                    var animation = new ObjectCodeAnimation();
                    foreach (var sequence in definition.Sequences)
                    {
                        if (!sequence.SectionExists || sequence.UseSpawnedObject) continue;
                        if (!obp._objectsDictionary.TryGetValue(sequence.ModelName, out var part))
                        {
                            Report.Warn(ship.getObjectIniName() + ": animation " + definition.Key + " moves " + sequence.ModelName + ", which the ship does not have");
                            continue;
                        }
                        var moves = new ObjectCodeAnimationSequence(sequence.SequenceKey, part, false, sequence.UseLauncherPositionOffsets, sequence.UseReverseLauncherPositionOffsets, sequence.Looping);
                        foreach (var step in sequence.Steps) moves.addSequenceData(step);
                        animation.addSequence(moves);
                    }
                    obp._codeAnimations[definition.Key] = animation;
                }
            }
        }

        /// <summary>Null when the name is empty or the ship has no such animation.</summary>
        public ObjectCodeAnimation Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var animation = ship.GetCodeAnimationByName(name);
            if (animation == null) Report.Warn(ship.getObjectIniName() + ": animation " + name + " not found");
            return animation;
        }

        /// <summary>Starts an animation from its first step. Returns it, or null.</summary>
        public ObjectCodeAnimation Play(string name)
        {
            var animation = Find(name);
            if (animation == null) return null;
            animation.playAnim();
            animation.evaluate(0f);                         // parts go to the first step at once, not at the next frame
            if (!playing.Contains(animation)) playing.Add(animation);
            return animation;
        }

        /// <summary>Seconds from start to end, or 0.</summary>
        public float Duration(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0f;
            return ship.GetCodeAnimationByName(name)?.getDuration() ?? 0f;
        }

        public static bool IsPlaying(ObjectCodeAnimation animation) => animation != null && animation.isPlaying();

        /// <summary>Called every frame while the mission runs.</summary>
        public void Update()
        {
            for (int i = playing.Count - 1; i >= 0; i--)
            {
                if (playing[i].isPlaying()) playing[i].update();
                else playing.RemoveAt(i);
            }
        }

        /// <summary>
        /// Where a part of the ship is at the end of an animation, and its heading there, without playing it.
        /// The part is put back to the first step at once, so nothing is seen.
        /// </summary>
        public static bool EndOf(ObjectCodeAnimation animation, GameObject part, System.Func<GameObject, Vector3> centreOf, out Vector3 position, out float heading)
        {
            position = Vector3.zero;
            heading = 0f;
            if (animation == null || part == null || animation.isPlaying()) return false;
            animation.setOpenState();
            position = centreOf(part);
            heading = part.transform.eulerAngles.y;
            animation.setClosedState();
            return true;
        }
    }
}
