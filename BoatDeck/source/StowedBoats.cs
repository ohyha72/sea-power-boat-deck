using System.Collections.Generic;
using System.Linq;
using SeaPower;
using UnityEngine;

namespace BoatDeck
{
    // The boats that can be seen on the ship model.
    //
    // Each entry of Boat1_Parts is a place for one boat. A place is either filled (its parts are shown) or empty.
    // Launches empty the last filled place, recoveries fill the first empty one. While a place is being animated it
    // belongs to its job, and the counting below leaves it alone.
    public partial class Deck
    {
        /// <summary>
        /// Shows as many stowed boats on the ship model as are on board. Boats with ShowParts=Moving are only shown on the
        /// way in or out, as boats in a well deck cannot be seen anyway.
        /// </summary>
        private void ShowStowedBoats()
        {
            foreach (var type in Boats)
            {
                int places = type.Parts.Length;
                if (type.Filled.Length != places) type.Filled = new bool[places];

                int onDeck = type.Ready + type.Servicing.Count + Jobs.Count(job => job.Boat == type && (job.Kind == JobKind.Launch || job.IsAnimating));
                int filled = type.Filled.Count(isFilled => isFilled);
                for (int i = places - 1; i >= 0 && filled > onDeck; i--)
                    if (type.Filled[i] && !type.Animated.Contains(i)) { type.Filled[i] = false; filled--; }
                for (int i = 0; i < places && filled < onDeck; i++)
                    if (!type.Filled[i] && !type.Animated.Contains(i)) { type.Filled[i] = true; filled++; }

                // the model of all boats together, while every place is filled and none is moving
                bool showAllTogether = type.FullParts.Length > 0 && onDeck > 0 && type.Animated.Count == 0 && type.Filled.All(isFilled => isFilled);
                var moving = new HashSet<int>(Jobs.Where(job => job.Boat == type && job.IsAnimating && job.Place >= 0).Select(job => job.Place));
                var shownPlaces = Enumerable.Range(0, places).Where(i => type.PartsOnlyWhileMoving ? moving.Contains(i) : type.Filled[i]);
                var visible = new HashSet<string>(showAllTogether && !type.PartsOnlyWhileMoving
                    ? type.FullParts
                    : shownPlaces.SelectMany(i => type.Parts[i]));
                foreach (var part in type.AllParts) ShowPart(part, visible.Contains(part));
            }
        }

        private void ShowPart(string name, bool visible)
        {
            var part = Part(name);
            if (part == null) return;
            if (part.activeSelf != visible) part.SetActive(visible);
            // Parts written with IsVisible=False (so that they stay hidden when Boat Deck is not loaded) have their
            // renderer switched off by the game: switch it on, or the boat would move unseen.
            if (visible)
                foreach (var renderer in part.GetComponents<Renderer>())
                    renderer.enabled = true;
        }

        private GameObject Part(string name) => Ship._obp._objectsDictionary.TryGetValue(name, out var part) ? part : null;

        /// <summary>The boat that leaves first: the last filled place that is not moving. -1 when there is none.</summary>
        private static int PlaceToLaunchFrom(BoatType type)
        {
            if (type.PartsOnlyWhileMoving) return FreePlace(type);
            for (int i = type.Filled.Length - 1; i >= 0; i--)
                if (type.Filled[i] && !type.Animated.Contains(i)) return i;
            return -1;
        }

        /// <summary>The first empty place that is not moving. -1 when there is none.</summary>
        private static int PlaceToRecoverTo(BoatType type)
        {
            if (type.PartsOnlyWhileMoving) return FreePlace(type);
            for (int i = 0; i < type.Filled.Length; i++)
                if (!type.Filled[i] && !type.Animated.Contains(i)) return i;
            return -1;
        }

        /// <summary>For boats only seen while moving, whose places are lanes rather than berths: the first lane not in use.</summary>
        private static int FreePlace(BoatType type)
        {
            for (int i = 0; i < type.Parts.Length; i++)
                if (!type.Animated.Contains(i)) return i;
            return -1;
        }

        /// <summary>The first part of a place, which is the one its animation moves and where the boat appears.</summary>
        private GameObject MainPartOf(BoatType type, int place) =>
            place >= 0 && place < type.Parts.Length && type.Parts[place].Length > 0 ? Part(type.Parts[place][0]) : null;

        /// <summary>
        /// The middle of a part's model, in the world. Some models are made in place on the ship and have their origin at
        /// the ship's centre, so the origin cannot be used. Works for hidden parts too.
        /// </summary>
        private static Vector3 CentreOf(GameObject part)
        {
            if (part.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                return part.transform.TransformPoint(filter.sharedMesh.bounds.center);
            return part.transform.position;
        }

        /// <summary>The animation of a place, or of the type when it has no places.</summary>
        private static string AnimationFor(string[] names, BoatType type, int place)
        {
            if (names.Length == 0) return null;
            if (type.Parts.Length == 0) return names[0];
            return place >= 0 && place < names.Length ? names[place] : null;
        }
    }
}
