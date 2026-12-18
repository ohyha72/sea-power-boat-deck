using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Noesis;
using SeaPower;
using SeapowerUI;
using SeapowerUI.ViewModels;
using UnityEngine;
using Grid = Noesis.Grid;
using Unit = SeapowerUI.ViewModels.Unit;

namespace BoatDeck
{
    /// <summary>The boats of one ship in the mission editor. The layout is in EditorPanel.xaml.</summary>
    public class MixViewModel : Shown
    {
        /// <summary>The editor's units and our data for them. Entries go away together with the unit.</summary>
        private static readonly ConditionalWeakTable<Unit, MixViewModel> Table = new ConditionalWeakTable<Unit, MixViewModel>();

        private readonly Unit unit;
        private string savedText, loadout;
        private List<BoatType> boats = new List<BoatType>();
        private float space;
        private bool visible, custom;
        private double capacityValue;
        private string capacityText = "";

        public ObservableCollection<BoatRow> Rows { get; } = new ObservableCollection<BoatRow>();
        public bool Visible { get => visible; set { Set(ref visible, value); Tell(nameof(ButtonText)); } }
        public string ButtonText => Texts.Get(visible ? "EditorClose" : "EditorOpen");
        public double CapacityValue { get => capacityValue; set => Set(ref capacityValue, value); }
        public string CapacityText { get => capacityText; set => Set(ref capacityText, value); }
        public DelegateCommand RemoveAllCommand { get; }

        /// <summary>Off: the ship carries what its file says.</summary>
        public bool Custom
        {
            get => custom;
            set
            {
                if (custom == value) return;
                Set(ref custom, value);
                if (value) Show();
                else
                {
                    savedText = null;
                    Read();
                }
            }
        }

        internal bool HasBoats => boats.Count > 0;
        private float Used => boats.Sum(type => type.Ready * type.Space);

        private MixViewModel(Unit unit, string savedText)
        {
            this.unit = unit;
            this.savedText = savedText;
            custom = !string.IsNullOrEmpty(savedText);
            RemoveAllCommand = new DelegateCommand((object _) => Custom, (object _) => RemoveAll());
            Read();
        }

        /// <summary>Reads the boats of the ship's present loadout.</summary>
        private void Read()
        {
            loadout = LoadoutOf(unit);
            var ini = Deck.ShipFile(unit.IniRef);
            string section = ini == null ? null : Deck.SectionFor(ini, loadout);
            boats = section == null ? new List<BoatType>() : Deck.ReadBoats(ini, section, unit.IniRef, out space);
            if (custom && !string.IsNullOrEmpty(savedText)) Deck.SetBoats(boats, space, savedText);

            Rows.Clear();
            foreach (var type in boats)
                Rows.Add(new BoatRow
                {
                    Boat = type,
                    Name = type.Name,
                    Loads = LoadRow.Of(type),
                    LoadChanged = Show,
                    InfoCommand = new DelegateCommand((object _) => Interface.OpenUnitReference(MissionEditorView.Instance, type)),
                    AddCommand = new DelegateCommand((object _) => CanAdd(type), (object _) => Add(type)),
                    RemoveCommand = new DelegateCommand((object _) => CanRemove(type), (object _) => Remove(type))
                });
            Show();
        }

        private static string LoadoutOf(Unit unit) => unit.SelectedLoadout?.Name ?? unit.LoadoutVariantString ?? "";

        /// <summary>Follows a change of the ship's loadout, which can have its own boats.</summary>
        internal void FollowLoadout()
        {
            if (LoadoutOf(unit) != loadout) Read();
        }

        private bool CanAdd(BoatType type) => Custom && type.Ready < type.Max && Used + type.Space <= space + Deck.Tolerance;
        private bool CanRemove(BoatType type) => Custom && type.Ready > 0;

        private void Add(BoatType type)
        {
            if (!CanAdd(type)) return;
            type.Ready++;
            Show();
        }

        private void Remove(BoatType type)
        {
            if (!CanRemove(type)) return;
            type.Ready--;
            Show();
        }

        private void RemoveAll()
        {
            foreach (var type in boats) type.Ready = 0;
            Show();
        }

        private void Show()
        {
            // only with boats: a loadout without a deck must not wipe the choice made for another one
            if (custom && boats.Count > 0) savedText = ToText();
            foreach (var row in Rows)
            {
                row.Amount = row.Boat.Ready + " x";
                if (!Mathf.Approximately(row.Boat.Space, 1f)) row.Amount += "   " + string.Format(Texts.Get("SpaceEach"), row.Boat.Space.ToString("0.#"));
                row.CanLoad = custom;
                row.AddCommand.RaiseCanExecuteChanged();
                row.RemoveCommand.RaiseCanExecuteChanged();
            }
            RemoveAllCommand.RaiseCanExecuteChanged();
            CapacityValue = Interface.Percent(Used, space);
            CapacityText = Interface.UsedOf(Used, space);
        }

        private string ToText() => string.Join("|", boats.Select(type => Deck.SavedText(type, type.Ready, type.Ready)));

        // ---- the link with the mission file

        internal static MixViewModel Of(Unit unit) => unit != null && Table.TryGetValue(unit, out var mix) ? mix : null;

        internal static void Load(Unit unit, MissionEditorViewModel editor)
        {
            Table.Remove(unit);
            if (editor == null || !Deck.HasAnySection(unit.IniRef)) return;

            string text = "";
            if (!string.IsNullOrEmpty(editor.Filename) && !string.IsNullOrEmpty(unit.UnitMissionFileReference))
                text = Utils.openIniFile(editor.Filename, true, false)?.readValue(unit.UnitMissionFileReference, "BoatDeck", "", false) ?? "";
            Table.Add(unit, new MixViewModel(unit, text));
        }

        /// <summary>The game makes a new unit when the name or type of a ship is changed; keep the boats if it is the same type.</summary>
        internal static void Copy(Unit from, Unit to)
        {
            var mix = Of(from);
            if (mix == null || !mix.custom || to == null || ReferenceEquals(from, to) || from.IniRef != to.IniRef) return;
            Table.Remove(to);
            Table.Add(to, new MixViewModel(to, mix.savedText));
        }

        internal void Write(IniHandler ini, string section)
        {
            FollowLoadout();
            if (custom && boats.Count > 0) ini.writeValue(section, "BoatDeck", ToText());
            else if (ini.doesKeyExist(section, "BoatDeck")) ini.RemoveKey(section, "BoatDeck");
        }
    }

    /// <summary>Puts the button and its window into the mission editor.</summary>
    internal static class EditorPanel
    {
        private static MissionEditorView knownView;
        private static FrameworkElement panel;
        private static MixViewModel shown;

        /// <summary>Called every frame, also when the editor is not open.</summary>
        public static void Update()
        {
            try
            {
                var view = MissionEditorView.Instance;
                if (view == null || !view.IsLoaded)
                {
                    knownView = null;
                    panel = null;
                    shown = null;
                    return;
                }
                if (!ReferenceEquals(view, knownView))
                {
                    knownView = view;
                    shown = null;
                    panel = Install(view);
                }
                if (panel != null) ShowSelectedShip();
            }
            catch (Exception e)
            {
                Report.Error("mission editor", e);
                panel = null;
            }
        }

        private static void ShowSelectedShip()
        {
            var group = MissionEditorViewModel.Instance?.SelectedGroup as GroupOfUnits;
            var mix = MixViewModel.Of(group?.SelectedUnitInGroup);
            mix?.FollowLoadout();
            if (mix != null && !mix.HasBoats) mix = null;
            if (ReferenceEquals(mix, shown)) return;

            if (shown != null) shown.Visible = false;
            shown = mix;
            panel.DataContext = mix;
            panel.Visibility = mix == null ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>Adds our button below the one of the air group. Returns null when the editor looks different from what we know.</summary>
        internal static FrameworkElement Install(FrameworkElement view)
        {
            var settings = view.FindName("groupSettings") as Panel;
            var grid = settings?.Children.OfType<Grid>().FirstOrDefault(g => g.RowDefinitions.Count >= 5 && g.ColumnDefinitions.Count >= 3);
            var button = Noesis.GUI.ParseXaml(Interface.Layout("EditorPanel.xaml")) as FrameworkElement;
            if (grid == null || button == null)
            {
                Report.Warn("the mission editor has an unknown layout; boats cannot be changed there");
                return null;
            }

            // make a new row and move everything after it down
            const int ourRow = 4, ourColumn = 2;
            grid.RowDefinitions.Insert(ourRow, new RowDefinition { Height = GridLength.Auto });
            foreach (var child in grid.Children.OfType<FrameworkElement>().ToList())
            {
                int row = Grid.GetRow(child);
                if (row >= ourRow) Grid.SetRow(child, row + 1);
            }

            Grid.SetRow(button, ourRow);
            Grid.SetColumn(button, ourColumn);
            button.Visibility = Visibility.Collapsed;
            grid.Children.Add(button);
            return button;
        }
    }

    /// <summary>The game calls this for every ship it puts into the editor, with the mission file still at hand.</summary>
    [HarmonyPatch(typeof(Unit), nameof(Unit.CreateFlightDeck))]
    internal static class EditorReadPatch
    {
        private static void Postfix(Unit __instance, MissionEditorViewModel ____missionEditorViewModel)
        {
            try { MixViewModel.Load(__instance, ____missionEditorViewModel); }
            catch (Exception e) { Report.Error("reading the mission", e); }
        }
    }

    [HarmonyPatch(typeof(GroupOfUnits), nameof(GroupOfUnits.EditUnitInfoInCurrentGroup))]
    internal static class EditorReplacePatch
    {
        private static void Prefix(GroupOfUnits __instance, out Unit __state) => __state = __instance.SelectedUnitInGroup;

        private static void Postfix(GroupOfUnits __instance, Unit __state)
        {
            try { if (__state != null) MixViewModel.Copy(__state, __instance.SelectedUnitInGroup); }
            catch (Exception e) { Report.Error("replacing a ship", e); }
        }
    }

    [HarmonyPatch(typeof(MissionEditorModel), "WriteGroupUnitCampaignValues")]
    internal static class EditorSavePatch
    {
        private static void Postfix(IniHandler ini, string section, Tuple<Unit, GroupOfUnits, int, MissionEditorViewModel.Side> unitData)
        {
            try { MixViewModel.Of(unitData?.Item1)?.Write(ini, section); }
            catch (Exception e) { Report.Error("writing the mission", e); }
        }
    }
}
