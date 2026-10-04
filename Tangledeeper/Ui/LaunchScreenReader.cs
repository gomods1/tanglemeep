using Tangledeeper.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tangledeeper.Ui {
    /// <summary>
    /// The Display Settings dialog (third-party <c>NewResolutionDialog</c>) that the game shows in
    /// <c>LaunchScene</c>, before the logos and title, on every launch until its "show dialog at next
    /// launch" box is unticked. It is plain uGUI driven by a <c>StandaloneInputModule</c>, outside the
    /// game's UIObject focus model, so neither the focus hook nor any overlay sees it — without this
    /// reader a blind player starts the game at a silent screen with nothing selected, where even
    /// Enter does nothing.
    ///
    /// <para>On appearance we select the PLAY button (so Enter starts the game, and the arrows have a
    /// starting point for uGUI's own navigation) and speak the title, the current settings and a hint.
    /// After that we speak whichever control uGUI selects as the player navigates — including the items
    /// of an open dropdown list — and a toggle's or dropdown's new value when it changes.</para>
    /// </summary>
    internal static class LaunchScreenReader {
        private const string SceneName = "LaunchScene";
        private const string RootName = "NewResolutionDialog";

        private static GameObject _root;
        private static bool _announced;
        private static GameObject _lastSelected;
        private static string _lastValue;

        /// <summary>Per-frame poll. <paramref name="interrupt"/> is false for the opening announcement
        /// (queued behind the startup line) and true for navigation feedback.</summary>
        public static MessageBuilder Poll(out bool interrupt) {
            interrupt = true;
            if (SceneManager.GetActiveScene().name != SceneName) {
                _root = null;
                _announced = false;
                _lastSelected = null;
                return null;
            }

            if (_root == null) {
                _root = GameObject.Find(RootName);
                if (_root == null) {
                    return null;
                }
            }

            Canvas canvas = _root.GetComponent<Canvas>();
            EventSystem es = EventSystem.current;
            if (canvas == null || !canvas.enabled || es == null) {
                return null;
            }

            var message = new MessageBuilder();
            if (!_announced) {
                Button play = FindPlayButton();
                if (play == null) {
                    return null; // dialog still building
                }
                _announced = true;
                interrupt = false;
                es.SetSelectedGameObject(play.gameObject);
                _lastSelected = play.gameObject;
                _lastValue = ValueOf(play.gameObject);

                message.Fragment(Text("Dialog/Titlebar/Title"));
                foreach (Dropdown d in _root.GetComponentsInChildren<Dropdown>()) {
                    message.ListItem(d.captionText != null ? d.captionText.text : null);
                }
                message.ListItem(ModStrings.LaunchHint);
                return message;
            }

            GameObject selected = es.currentSelectedGameObject;
            if (selected == null) {
                return null;
            }

            string value = ValueOf(selected);
            if (selected != _lastSelected) {
                _lastSelected = selected;
                _lastValue = value;
                DescribeControl(selected, message);
                return message;
            }

            if (value != _lastValue) {
                _lastValue = value;
                message.Fragment(value);
                return message;
            }
            return null;
        }

        private static Button FindPlayButton() {
            Transform t = _root.transform.Find("Dialog/Buttons/PlayButton");
            return t != null ? t.GetComponent<Button>() : null;
        }

        private static string Text(string path) {
            Transform t = _root.transform.Find(path);
            TMP_Text tmp = t != null ? t.GetComponent<TMP_Text>() : null;
            return tmp != null ? tmp.text : null;
        }

        // Label + role (+ state) of a selected uGUI control. Dropdown list items are Toggles created
        // under the open "Dropdown List"; they read as their item text alone, like a menu entry.
        private static void DescribeControl(GameObject go, MessageBuilder message) {
            Dropdown dropdown = go.GetComponent<Dropdown>();
            if (dropdown != null) {
                message.Fragment(dropdown.captionText != null ? dropdown.captionText.text : go.name)
                    .Fragment(ModStrings.Dropdown);
                AppendDisabled(go, message);
                return;
            }

            Toggle toggle = go.GetComponent<Toggle>();
            if (toggle != null) {
                string label = LabelText(go);
                if (go.GetComponentInParent<Dropdown>() != null) {
                    message.Fragment(label);
                    if (toggle.isOn) {
                        message.Fragment(ModStrings.Selected);
                    }
                    return;
                }
                message.Fragment(label).Fragment(ModStrings.Checkbox)
                    .Fragment(toggle.isOn ? ModStrings.Checked : ModStrings.NotChecked);
                return;
            }

            if (go.GetComponent<Button>() != null) {
                message.Fragment(LabelText(go)).Fragment(ModStrings.Button);
                AppendDisabled(go, message);
                return;
            }

            message.Fragment(LabelText(go));
        }

        private static void AppendDisabled(GameObject go, MessageBuilder message) {
            Selectable s = go.GetComponent<Selectable>();
            if (s != null && !s.interactable) {
                message.Fragment(ModStrings.Unavailable);
            }
        }

        // The state that should be re-spoken when it changes under a still-selected control.
        private static string ValueOf(GameObject go) {
            Dropdown dropdown = go.GetComponent<Dropdown>();
            if (dropdown != null) {
                return dropdown.captionText != null ? dropdown.captionText.text : null;
            }
            Toggle toggle = go.GetComponent<Toggle>();
            if (toggle != null) {
                return toggle.isOn ? ModStrings.Checked : ModStrings.NotChecked;
            }
            return null;
        }

        private static string LabelText(GameObject go) {
            TMP_Text tmp = go.GetComponentInChildren<TMP_Text>();
            if (tmp != null && !string.IsNullOrEmpty(tmp.text)) {
                return tmp.text;
            }
            Text text = go.GetComponentInChildren<Text>();
            if (text != null && !string.IsNullOrEmpty(text.text)) {
                return text.text;
            }
            return go.name;
        }
    }
}
