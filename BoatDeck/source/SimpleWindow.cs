using System;
using System.Collections.Generic;
using System.Linq;
using SeaPower;
using SeapowerUI.ViewModels;
using UnityEngine;

namespace BoatDeck
{
    // The simple window. It is only used when the tab in the game's Unit Status window cannot be, after a game update
    // that has changed that window too much.
    internal partial class DeckRunner
    {
        private const int WindowId = 0x0BD1, ButtonId = 0x0BD2;

        private Deck deck;
        private List<ObjectBase> boatsAtSea = new List<ObjectBase>();
        private float secondsToNextLook;
        private bool isOpen, hudVisible;
        private bool mouseOverWindow, dragStartedOnWindow;

        /// <summary>The last click. It is carried out in UpdateSimpleWindow, never while drawing.</summary>
        private Action clicked;

        private Rect window, openButton;
        private Vector2 scroll;
        private GUIStyle windowStyle, headingStyle, textStyle, buttonStyle, mainButtonStyle;
        private Texture2D windowColour, barColour, barBackColour;

        private static float Scale => Mathf.Max(0.5f, Screen.height / 1080f);
        private static Vector2 MousePosition => new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / Scale;

        private void Awake()
        {
            openButton = new Rect(PlayerPrefs.GetFloat("BoatDeck.BX", 780), PlayerPrefs.GetFloat("BoatDeck.BY", 60), 150, 42);
            window = new Rect(PlayerPrefs.GetFloat("BoatDeck.WX", 60), PlayerPrefs.GetFloat("BoatDeck.WY", 180), 580, 520);
        }

        private void OnDisable() => KeepClicksFromMap(false);

        private void UpdateSimpleWindow()
        {
            var click = clicked;
            clicked = null;
            click?.Invoke();

            var ship = Singleton<RenderPosition>.Instance.getSelectedObject();
            if (shipToOpen != null)
            {
                if (ship == shipToOpen) OpenSimpleWindow();
                shipToOpen = null;
            }
            deck = ship != null && ship.AcceptsOrdersFromPlayer ? Deck.Of(ship) : null;
            hudVisible = MainGameViewModel.GetHudVisible();

            secondsToNextLook -= Time.unscaledDeltaTime;
            if (deck != null && isOpen && secondsToNextLook <= 0)
            {
                secondsToNextLook = 0.5f;
                boatsAtSea = deck.AtSea();
            }

            bool over = deck != null && hudVisible && (isOpen ? window : openButton).Contains(MousePosition);
            if (!Input.GetMouseButton(0)) dragStartedOnWindow = false;
            else if (Input.GetMouseButtonDown(0)) dragStartedOnWindow = over;
            KeepClicksFromMap(over || dragStartedOnWindow);
        }

        private void OpenSimpleWindow()
        {
            isOpen = true;
            secondsToNextLook = 0;
        }

        private void CloseSimpleWindow()
        {
            deck = null;
            isOpen = false;
            clicked = null;
            boatsAtSea.Clear();
            KeepClicksFromMap(false);
        }

        /// <summary>The game's own switch that keeps clicks on a window away from the map.</summary>
        private void KeepClicksFromMap(bool on)
        {
            if (on == mouseOverWindow) return;
            mouseOverWindow = on;
            if (Singleton<MouseControlState>.InstanceExists()) Singleton<MouseControlState>.Instance.setMouseIsOverUIWindow(on);
        }

        // ------------------------------------------------------------ drawing

        private void OnGUI()
        {
            if (deck == null || !hudVisible) return;
            try
            {
                PrepareStyles();
                var oldMatrix = GUI.matrix;
                GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
                if (isOpen)
                {
                    string title = Texts.Get("Title") + "  -  " + deck.Ship.getName();
                    window = KeepOnScreen(GUI.Window(WindowId, window, DrawWindow, title, windowStyle), window, "BoatDeck.W");
                }
                else openButton = KeepOnScreen(GUI.Window(ButtonId, openButton, DrawOpenButton, GUIContent.none, GUI.skin.box), openButton, "BoatDeck.B");
                GUI.matrix = oldMatrix;
            }
            catch (ExitGUIException) { throw; }              // Unity uses this one itself
            catch (Exception e)
            {
                isOpen = false;
                Report.Error("drawing", e);
            }
        }

        /// <summary>Also remembers the place of a window that was moved.</summary>
        private static Rect KeepOnScreen(Rect now, Rect before, string setting)
        {
            now.x = Mathf.Clamp(now.x, 0, Mathf.Max(0, Screen.width / Scale - now.width));
            now.y = Mathf.Clamp(now.y, 0, Mathf.Max(0, Screen.height / Scale - now.height));
            if (now != before)
            {
                PlayerPrefs.SetFloat(setting + "X", now.x);
                PlayerPrefs.SetFloat(setting + "Y", now.y);
            }
            return now;
        }

        private void DrawOpenButton(int id)
        {
            GUI.Label(new Rect(5, 8, 14, 24), "::", textStyle);
            if (GUI.Button(new Rect(20, 5, 124, 32), Texts.Get("Title"), mainButtonStyle)) clicked = OpenSimpleWindow;
            GUI.DragWindow();
        }

        private void DrawWindow(int id)
        {
            if (GUI.Button(new Rect(window.width - 36, 5, 28, 24), "X", buttonStyle)) clicked = () => isOpen = false;
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label(Texts.Get("Aboard"), headingStyle);
            foreach (var type in deck.Boats) DrawBoatType(deck, type);

            GUILayout.Space(8);
            GUILayout.Label(Texts.Get("Queue"), headingStyle);
            if (deck.Jobs.Count == 0) GUILayout.Label(Texts.Get("Nothing"), textStyle);
            foreach (var job in deck.Jobs) DrawJob(deck, job);

            GUILayout.Space(8);
            GUILayout.Label(Texts.Get("AtSea"), headingStyle);
            if (deck.FromStores) GUILayout.Label(Texts.Get("OneWay"), textStyle);
            var boats = boatsAtSea.Where(boat => deck.TypeOf(boat) != null).ToList();
            if (boats.Count == 0) GUILayout.Label(Texts.Get("NoneAtSea"), textStyle);
            foreach (var boat in boats) DrawBoatAtSea(deck, boat);

            if (deck.Message != null)
            {
                GUILayout.Space(6);
                GUILayout.Label(Texts.Get(deck.Message), textStyle);
            }
            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0, 0, window.width - 40, 32));
        }

        private void DrawBoatType(Deck deck, BoatType type)
        {
            string state = type.Ready + "/" + type.Capacity + " " + Texts.Get("Ready");
            if (type.Servicing.Count > 0) state += ", " + type.Servicing.Count + " " + Texts.Get("Servicing") + " (" + Interface.Clock(type.Servicing.Min()) + ")";

            GUILayout.BeginHorizontal();
            GUILayout.Label(type.Name, textStyle, GUILayout.Width(210));
            GUILayout.Label(state, textStyle, GUILayout.Width(190));
            GUILayout.FlexibleSpace();

            // the button shows the load; a click goes on to the next one
            if (type.Loads.Count > 1 && GUILayout.Button(type.Load.Name, buttonStyle, GUILayout.MaxWidth(120)))
                clicked = () => type.Load = type.Loads[(type.Loads.IndexOf(type.Load) + 1) % type.Loads.Count];

            GUI.enabled = type.Ready > 0;
            if (GUILayout.Button(Texts.Get("Launch"), mainButtonStyle, GUILayout.Width(70))) clicked = () => deck.QueueLaunch(type);
            if (GUILayout.Button(Texts.Get("All"), buttonStyle, GUILayout.Width(40))) clicked = () => { while (deck.QueueLaunch(type)) { } };
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawJob(Deck deck, Job job)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Texts.Get(job.Kind == JobKind.Launch ? "Launching" : "Recovering") + " " + job.Boat.Name, textStyle, GUILayout.Width(230));

            var bar = GUILayoutUtility.GetRect(210, 22);
            float done = Mathf.Clamp01(1 - job.SecondsLeft / job.SecondsTotal);
            GUI.DrawTexture(bar, barBackColour);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * done, bar.height), barColour);
            GUI.Label(new Rect(bar.x + 6, bar.y, bar.width - 8, bar.height), Interface.StateOf(job, deck), textStyle);

            GUI.enabled = job.CanCancel;
            if (GUILayout.Button(Texts.Get("Cancel"), buttonStyle, GUILayout.Width(64))) clicked = () => deck.Cancel(job);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawBoatAtSea(Deck deck, ObjectBase boat)
        {
            float distance = deck.Distance(boat);
            bool hasJob = deck.HasJobFor(boat);

            GUILayout.BeginHorizontal();
            GUILayout.Label(boat.getName(), textStyle, GUILayout.Width(200));
            GUILayout.Label(distance.ToString("0.0") + " nm", textStyle, GUILayout.Width(64));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Texts.Get("Select"), buttonStyle, GUILayout.Width(60))) clicked = () => Select(boat);

            GUI.enabled = !hasJob;
            if (GUILayout.Button(Texts.Get("CallBack"), buttonStyle, GUILayout.Width(80))) clicked = () => deck.CallBack(boat);

            GUI.enabled = deck.CanRecover && !hasJob && distance <= deck.RecoveryRange && deck.Room(deck.TypeOf(boat));
            if (GUILayout.Button(Texts.Get("Recover"), mainButtonStyle, GUILayout.Width(76))) clicked = () => deck.QueueRecovery(boat);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void PrepareStyles()
        {
            if (windowStyle != null && windowColour != null) return;
            windowColour = PlainColour(0.07f, 0.10f, 0.14f, 0.95f);
            barColour = PlainColour(0.20f, 0.55f, 0.78f, 1f);
            barBackColour = PlainColour(0.16f, 0.20f, 0.25f, 1f);

            windowStyle = new GUIStyle(GUI.skin.window) { fontSize = 17, fontStyle = FontStyle.Bold, padding = new RectOffset(14, 14, 34, 10) };
            foreach (var state in new[] { windowStyle.normal, windowStyle.onNormal })
            {
                state.background = windowColour;
                state.textColor = Color.white;
            }
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip };
            textStyle.normal.textColor = new Color(0.88f, 0.91f, 0.94f);
            headingStyle = new GUIStyle(textStyle) { fontStyle = FontStyle.Bold, fontSize = 15 };
            headingStyle.normal.textColor = new Color(0.55f, 0.82f, 1f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14 };
            mainButtonStyle = new GUIStyle(buttonStyle) { fontStyle = FontStyle.Bold };
        }

        private static Texture2D PlainColour(float red, float green, float blue, float opacity)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, new Color(red, green, blue, opacity));
            texture.Apply();
            return texture;
        }
    }
}
