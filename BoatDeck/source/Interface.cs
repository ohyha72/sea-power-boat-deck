using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Noesis;
using SeaPower;
using SeapowerUI;
using SeapowerUI.ViewModels;
using UnityEngine;

namespace BoatDeck
{
    /// <summary>Base of everything that is shown: tells the interface what has changed.</summary>
    public abstract class Shown : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void Tell(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));

        protected void Set<T>(ref T field, T value, [CallerMemberName] string property = "")
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;
            Tell(property);
        }
    }

    internal static class Interface
    {
        /// <summary>A layout file of this mod, with the %Words% replaced by texts.</summary>
        public static string Layout(string file)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("BoatDeck." + file))
            using (var reader = new StreamReader(stream))
                return Regex.Replace(reader.ReadToEnd(), "%(\\w+)%", word => System.Security.SecurityElement.Escape(Texts.Get(word.Groups[1].Value)));
        }

        public static string UsedOf(float used, float all) => used.ToString("0.#") + " / " + all.ToString("0.#");

        /// <summary>For progress bars. The game's own bars never get exactly 0 either.</summary>
        public static double Percent(float used, float all) => 0.001 + 100.0 * Mathf.Clamp01(all <= 0 ? 0 : used / all);

        public static string Clock(float seconds)
        {
            int whole = Mathf.CeilToInt(Mathf.Max(0, seconds));
            return whole / 60 + ":" + (whole % 60).ToString("00");
        }

        /// <summary>What a job is doing: the reason why it waits, the time left, or that it has not begun.</summary>
        public static string StateOf(Job job, Deck deck)
        {
            if (job.Waiting != null) return string.Format(Texts.Get(job.Waiting), job.Waiting == "TooFast" ? deck.MaxSpeed : deck.RecoveryRange);
            return job.SecondsLeft < job.SecondsTotal ? Clock(job.SecondsLeft) : Texts.Get("Queued");
        }

        /// <summary>Opens the game's own page about a boat.</summary>
        public static void OpenUnitReference(UIElement window, BoatType type)
        {
            if (window == null) return;
            string loadout = type.Load.Loadout == "Default" ? null : type.Load.Loadout;
            WindowHostCommands.OpenWindowCommand.Execute(new ObjectInformationViewModel(window, type.Load.File, 0, true, loadout), window);
        }
    }

    /// <summary>A line in the list of loads.</summary>
    public class LoadRow
    {
        internal Load Load;
        public string Name { get; internal set; }

        internal static List<LoadRow> Of(BoatType type) => type.Loads.Select(load => new LoadRow { Load = load, Name = NameOf(load) }).ToList();

        private static string NameOf(Load load) => load.Troops > 0 ? load.Name + " (" + string.Format(Texts.Get("UpTo"), load.Troops) + ")" : load.Name;
    }

    /// <summary>A boat type in the list of the tab, or a line in the mission editor's window.</summary>
    public class BoatRow : Shown
    {
        internal BoatType Boat;
        internal Action LoadChanged;
        private string amount = "";
        private bool canLoad;

        public string Name { get; internal set; }
        public string Amount { get => amount; set => Set(ref amount, value); }

        public List<LoadRow> Loads { get; internal set; } = new List<LoadRow>();
        public bool HasLoads => Loads.Count > 1;

        /// <summary>The load can be changed here.</summary>
        public bool CanLoad { get => canLoad; set => Set(ref canLoad, value); }

        public LoadRow SelectedLoad
        {
            get => Loads.FirstOrDefault(row => row.Load == Boat.Load);
            set
            {
                if (value == null || value.Load == Boat.Load) return;
                Boat.Load = value.Load;
                Tell(nameof(SelectedLoad));
                LoadChanged?.Invoke();
            }
        }

        public DelegateCommand InfoCommand { get; internal set; }
        public DelegateCommand AddCommand { get; internal set; }
        public DelegateCommand RemoveCommand { get; internal set; }
    }
}
