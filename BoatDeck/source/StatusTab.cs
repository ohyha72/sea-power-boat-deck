using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Noesis;
using SeaPower;
using SeapowerUI;
using SeapowerUI.ViewModels;
using UnityEngine;
using Grid = Noesis.Grid;

namespace BoatDeck
{
    /// <summary>A line in one of the two tables of the tab.</summary>
    public class DeckRow : Shown
    {
        /// <summary>What the line stands for, to find it again at the next refresh.</summary>
        internal object Key;
        private string task = "", name = "", info = "";
        private bool canAct;

        public string Task { get => task; set => Set(ref task, value); }
        public string Name { get => name; set => Set(ref name, value); }
        public string Info { get => info; set => Set(ref info, value); }
        public bool CanAct { get => canAct; set => Set(ref canAct, value); }
        public DelegateCommand Command { get; internal set; }
        public DelegateCommand SelectCommand { get; internal set; }
    }

    /// <summary>Everything the tab shows for one ship. The layout is in StatusTab.xaml.</summary>
    public class DeckViewModel : Shown
    {
        internal readonly Deck Deck;
        private double capacityValue, dockValue, speedValue;
        private string capacityText = "", dockText = "", speedText = "", message = "", waterTitle = "";
        private BoatRow selected;
        private int count;

        public ObservableCollection<BoatRow> Boats { get; } = new ObservableCollection<BoatRow>();
        public ObservableCollection<int> Counts { get; } = new ObservableCollection<int>();
        public ObservableCollection<DeckRow> Tasks { get; } = new ObservableCollection<DeckRow>();
        public ObservableCollection<DeckRow> Water { get; } = new ObservableCollection<DeckRow>();

        public double CapacityValue { get => capacityValue; set => Set(ref capacityValue, value); }
        public double DockValue { get => dockValue; set => Set(ref dockValue, value); }
        public double SpeedValue { get => speedValue; set => Set(ref speedValue, value); }
        public string CapacityText { get => capacityText; set => Set(ref capacityText, value); }
        public string DockText { get => dockText; set => Set(ref dockText, value); }
        public string SpeedText { get => speedText; set => Set(ref speedText, value); }
        public string WaterTitle { get => waterTitle; set => Set(ref waterTitle, value); }

        public string Message { get => message; set { Set(ref message, value); Tell(nameof(HasMessage)); } }
        public bool HasMessage => !string.IsNullOrEmpty(message);

        public BoatRow SelectedBoat
        {
            get => selected;
            set
            {
                if (value == null) return;
                Set(ref selected, value);
                FillCounts();
                Tell(nameof(HasLoads));
            }
        }
        public bool HasLoads => selected != null && selected.HasLoads;

        /// <summary>How many to launch.</summary>
        public int Count { get => count; set => Set(ref count, value); }

        public DelegateCommand AllCommand { get; }
        public DelegateCommand LaunchCommand { get; }
        public DelegateCommand RecoverAllCommand { get; }

        public DeckViewModel(Deck deck)
        {
            Deck = deck;
            AllCommand = new DelegateCommand((object _) => { if (Counts.Count > 0) Count = Counts.Max(); });
            LaunchCommand = new DelegateCommand((object _) => LaunchSelected());
            RecoverAllCommand = new DelegateCommand((object _) => RecoverAll());
            Refresh();
        }

        private void LaunchSelected()
        {
            var type = selected?.Boat;
            int number = Math.Min(count, type?.Ready ?? 0);
            for (int i = 0; i < number; i++) Deck.QueueLaunch(type);
            Refresh();
        }

        private void RecoverAll()
        {
            foreach (var boat in Deck.AtSea())
                if (!Deck.IsReturning(boat)) Deck.Return(boat);
            Refresh();
        }

        /// <summary>The numbers 1, 2, 3 ... to choose from.</summary>
        private void FillCounts()
        {
            int ready = selected?.Boat.Ready ?? 0;
            if (Counts.Count == ready) return;
            while (Counts.Count > ready) Counts.RemoveAt(Counts.Count - 1);
            while (Counts.Count < ready) Counts.Add(Counts.Count + 1);
            Count = ready == 0 ? 0 : Mathf.Clamp(count, 1, ready);
        }

        internal void Refresh()
        {
            if (Deck.Ship == null) return;
            RefreshBoats();
            RefreshBars();
            UpdateRows(Tasks, TaskRows());
            UpdateRows(Water, WaterRows());
            WaterTitle = Texts.Get(Water.Count > 0 ? "AtSea" : "NoneAtSea");
            Message = Deck.Message != null ? Texts.Get(Deck.Message) : Deck.FromStores ? Texts.Get("OneWay") : "";
        }

        private void RefreshBoats()
        {
            foreach (var type in Deck.Boats)
            {
                var row = Boats.FirstOrDefault(known => known.Boat == type);
                if (row == null)
                {
                    bool onlyOfferedInTheEditor = type.Capacity == 0 && Deck.Aboard(type) == 0;
                    if (onlyOfferedInTheEditor) continue;
                    var info = new DelegateCommand((object _) => Interface.OpenUnitReference(MainGameView.Instance, type));
                    row = new BoatRow { Boat = type, Name = type.Name, Loads = LoadRow.Of(type), InfoCommand = info };
                    Boats.Add(row);
                }
                row.Amount = "(" + type.Ready + ")";
            }
            if (selected == null && Boats.Count > 0) SelectedBoat = Boats.FirstOrDefault(row => row.Boat.Ready > 0) ?? Boats[0];
            FillCounts();
        }

        private void RefreshBars()
        {
            CapacityValue = Interface.Percent(Deck.Used, Deck.Space);
            CapacityText = Interface.UsedOf(Deck.Used, Deck.Space);

            int busy = Math.Min(Deck.Jobs.Count, Deck.SimultaneousJobs);
            DockValue = Interface.Percent(busy, Deck.SimultaneousJobs);
            DockText = busy + " / " + Deck.SimultaneousJobs;

            float knots = Mathf.Abs(Deck.Ship._velocityInKnots);
            SpeedValue = Interface.Percent(knots, Deck.MaxSpeed);
            SpeedText = knots.ToString("0") + " / " + Deck.MaxSpeed.ToString("0.#") + " kn";
        }

        /// <summary>Dock work: launches and recoveries, boats on their way back, boats in service.</summary>
        private List<DeckRow> TaskRows()
        {
            var rows = new List<DeckRow>();
            foreach (var job in Deck.Jobs)
                rows.Add(new DeckRow
                {
                    Key = job,
                    Task = Texts.Get(job.Kind == JobKind.Launch ? "Launching" : "Recovering"),
                    Name = NameOf(job),
                    Info = Interface.StateOf(job, Deck),
                    CanAct = job.CanCancel,
                    Command = new DelegateCommand((object _) => { Deck.Cancel(job); Refresh(); })
                });

            foreach (var boat in Deck.Returning)
            {
                var type = Deck.TypeOf(boat);
                if (type == null) continue;
                float distance = Deck.Distance(boat);
                bool waitsForRoom = distance <= Deck.RecoveryRange && !Deck.Room(type);
                rows.Add(new DeckRow
                {
                    Key = boat,
                    Task = Texts.Get("Returning"),
                    Name = boat.getName(),
                    Info = waitsForRoom ? Texts.Get("DeckFull") : distance.ToString("0.0") + " nm",
                    CanAct = true,
                    Command = new DelegateCommand((object _) => { Deck.CancelReturn(boat); Refresh(); })
                });
            }

            foreach (var type in Deck.Boats)
                for (int i = 0; i < type.Servicing.Count; i++)
                    rows.Add(new DeckRow { Key = type.Id + "#" + i, Task = Texts.Get("Service"), Name = type.Name, Info = Interface.Clock(type.Servicing[i]) });
            return rows;
        }

        private static string NameOf(Job job)
        {
            // a recovered boat has left the world while its animation plays, so its name was kept when the job was queued
            if (!string.IsNullOrEmpty(job.UnitName)) return job.UnitName;
            if (job.Load != null && job.Boat.Loads.Count > 1) return job.Boat.Name + ", " + job.Load.Name;
            return job.Boat.Name;
        }

        private List<DeckRow> WaterRows()
        {
            var rows = new List<DeckRow>();
            foreach (var boat in Deck.AtSea())
                rows.Add(new DeckRow
                {
                    Key = boat,
                    Name = boat.getName(),
                    Task = Deck.TypeOf(boat).Name,
                    Info = Deck.Distance(boat).ToString("0.0") + " nm",
                    CanAct = Deck.CanRecover && !Deck.IsReturning(boat) && !Deck.HasJobFor(boat),
                    Command = new DelegateCommand((object _) => { Deck.Return(boat); Refresh(); }),
                    SelectCommand = new DelegateCommand((object _) => DeckRunner.Later(() => DeckRunner.Select(boat)))
                });
            return rows;
        }

        /// <summary>Changes existing lines instead of replacing them, so that the interface does not rebuild the table all the time.</summary>
        private static void UpdateRows(ObservableCollection<DeckRow> shown, List<DeckRow> wanted)
        {
            for (int i = shown.Count - 1; i >= 0; i--)
                if (!wanted.Any(row => Equals(row.Key, shown[i].Key))) shown.RemoveAt(i);

            for (int i = 0; i < wanted.Count; i++)
            {
                int at = i;
                while (at < shown.Count && !Equals(shown[at].Key, wanted[i].Key)) at++;
                if (at == shown.Count) { shown.Insert(i, wanted[i]); continue; }
                if (at != i) shown.Move(at, i);

                shown[i].Task = wanted[i].Task;
                shown[i].Name = wanted[i].Name;
                shown[i].Info = wanted[i].Info;
                shown[i].CanAct = wanted[i].CanAct;
            }
        }
    }

    /// <summary>Puts the tab into the game's Unit Status window and keeps it up to date.</summary>
    internal static class StatusTab
    {
        /// <summary>Our own value next to the game's tabs.</summary>
        private const UnitStatusTab Kind = (UnitStatusTab)0x0BD;
        private static readonly FieldInfo UnitField = AccessTools.Field(typeof(UnitStatusViewModel), "_unit");

        private static UnitStatusViewModel tabOwner;
        private static UnitStatusTabViewModel tab;
        private static ObjectBase shownShip;
        private static float secondsToNextRefresh;
        private static bool? works;                      // null until it has been tried
        private static int failuresInARow;

        /// <summary>False when the game's window has changed too much; the simple window is used then.</summary>
        public static bool Works => works ?? false;

        public static void Update()
        {
            var window = Globals._mainGameViewModel?.UnitStatus;
            if (works == false || window == null) return;
            try
            {
                if (works == null) works = UnitField != null && Noesis.GUI.ParseXaml(Interface.Layout("StatusTab.xaml")) is FrameworkElement;
                if (works == false) return;
                Refresh(window);
                failuresInARow = 0;
            }
            catch (Exception e)
            {
                // one bad refresh is skipped; only a tab that keeps failing is replaced by the simple window
                if (works == true && ++failuresInARow < 10) { Report.Error("refreshing the Unit Status tab", e); return; }
                GiveUp();
                Report.Error("the Unit Status tab cannot be used, showing the simple window instead", e);
            }
        }

        private static void Refresh(UnitStatusViewModel window)
        {
            var ourTab = TabIn(window);
            var ship = UnitField.GetValue(window) as ObjectBase;

            secondsToNextRefresh -= Time.unscaledDeltaTime;
            if (secondsToNextRefresh <= 0) secondsToNextRefresh = 0.25f;
            else if (ReferenceEquals(ship, shownShip)) return;
            shownShip = ship;

            var deck = Deck.Of(ship);
            if (deck == null)
            {
                ourTab.IsAvailable = false;
                ourTab.Content = null;
                return;
            }

            if (!(ourTab.Content is DeckViewModel content) || content.Deck != deck) ourTab.Content = new DeckViewModel(deck);
            else if (Globals._mainGameViewModel.UnitStatusVisible && ourTab.IsSelected) content.Refresh();
            ourTab.IsAvailable = true;
        }

        /// <summary>Opens the tab. Works once the ship is the selected one.</summary>
        public static bool Open(ObjectBase ship)
        {
            var game = Globals._mainGameViewModel;
            if (!Works || game?.UnitStatus == null || tab == null || !tab.IsAvailable) return false;
            if (!ReferenceEquals(UnitField.GetValue(game.UnitStatus), ship)) return false;
            game.ShowUnitStatus(Kind);
            return true;
        }

        /// <summary>Our tab in this window, next to the flight deck. Adds it the first time.</summary>
        private static UnitStatusTabViewModel TabIn(UnitStatusViewModel window)
        {
            if (window == null || UnitField == null) return null;
            if (window == tabOwner) return tab;

            tabOwner = window;
            shownShip = null;
            tab = window.Tabs.FirstOrDefault(known => known.Kind == Kind);
            if (tab == null)
            {
                tab = new UnitStatusTabViewModel(window, Kind, Texts.Get("Title"));
                window.Tabs.Insert(window.Tabs.IndexOf(window.FlightDeckTab) + 1, tab);
            }
            return tab;
        }

        internal static void AddPanel(UnitStatusView view)
        {
            var host = Host(view.Content);
            var panel = Noesis.GUI.ParseXaml(Interface.Layout("StatusTab.xaml")) as FrameworkElement;
            if (host == null || panel == null)
            {
                GiveUp();
                Report.Warn("the Unit Status window has an unknown layout, showing the simple window instead");
                return;
            }
            panel.DataContext = TabIn(Globals._mainGameViewModel?.UnitStatus);
            host.Children.Add(panel);
            view.Loaded += (object sender, RoutedEventArgs e) => panel.DataContext = TabIn(Globals._mainGameViewModel?.UnitStatus);
        }

        /// <summary>
        /// Where the game keeps the contents of its tabs: in the second row of the window is a border, in it a grid,
        /// and in that a grid that is visible while a unit is selected. That one has a grid for each tab.
        /// </summary>
        internal static Grid Host(object content)
        {
            var border = (content as Grid)?.Children.OfType<Border>().FirstOrDefault(b => Grid.GetRow(b) == 1);
            return (border?.Child as Grid)?.Children.OfType<Grid>().FirstOrDefault();
        }

        private static void GiveUp()
        {
            works = false;
            if (tab != null) tab.IsAvailable = false;
        }
    }

    [HarmonyPatch(typeof(UnitStatusView), MethodType.Constructor)]
    internal static class StatusViewPatch
    {
        private static void Postfix(UnitStatusView __instance)
        {
            try { if (Application.isPlaying) StatusTab.AddPanel(__instance); }
            catch (Exception e) { Report.Error("adding the tab", e); }
        }
    }
}
