using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed partial class OperationsConsole
    {
        private static readonly string[] Actions =
        {
            "forward", "backward", "left", "right", "run", "jump", "desk", "flashlight", "view", "back",
            "monitor", "spotlights", "fog", "journal", "radio", "status", "power", "receiver", "descend", "console"
        };
        private readonly Button[] bindingButtons = new Button[Actions.Length];
        private readonly RectTransform[] bindingPages = new RectTransform[2];
        private Button[] bindingTabs;
        private RectTransform captureLayer;
        private Text captureHint;
        private int waiting = -1;
        internal bool Capturing => waiting >= 0;
        internal bool CanOpenTerminal => !Capturing && !invite.gameObject.activeSelf &&
            (!WatchKeys.IsPrimaryClick(Bind.Console) || !player.IsInterfaceOpen && player.IsWalking);

        private static string ActionName(int i) => "⟦controls." + Actions[i] + "⟧";

        private void BuildControlsGuide(RectTransform page)
        {
            bindingTabs = Segmented(page, new[] { "⟦controls.basic⟧", "⟦controls.tools⟧" },
                new Rect(0, 0, 612, 32), ShowBindings);
            for (int n = 0; n < 2; n++)
            {
                var group = bindingPages[n] = Layer(page, "Bindings " + n);
                for (int j = 0; j < 10; j++)
                {
                    int i = n * 10 + j;
                    int x = j / 5 * 316, y = 40 + j % 5 * 36;
                    Label(group, ActionName(i), new Rect(x, y, 180, 30), TypeScale.Body, Ink);
                    bindingButtons[i] = Button(group, WatchKeys.Label((Bind)i), new Rect(x + 184, y, 112, 30), () =>
                    {
                        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                        waiting = i;
                        captureHint.SetLocalized(ActionName(i) + "   /   ⟦controls.press⟧");
                        captureLayer.SetAsLastSibling();
                        captureLayer.gameObject.SetActive(true);
                    });
                }
            }
            Label(page, "⟦settings.roles⟧", new Rect(0, 222, 612, 46), TypeScale.Body, Muted);
            captureLayer = Layer(options, "Key capture");
            Dim(captureLayer, new Color32(5, 10, 12, 221));
            var card = Panel(captureLayer, "Capture", new Vector2(.5f, .5f), Vector2.zero, new Vector2(650, 92));
            captureHint = Label(card, "", new Rect(16, 8, 618, 76), 18, Accent, TextAnchor.MiddleCenter);
            captureLayer.gameObject.SetActive(false);
            ShowBindings(0);
        }

        private void ShowBindings(int page)
        {
            for (int i = 0; i < 2; i++)
            {
                bindingPages[i].gameObject.SetActive(page == i);
                SetSelected(bindingTabs[i], page == i);
            }
        }

        internal void ReadBinding()
        {
            int code = WatchKeys.Capture();
            if (code == 0) return;
            if (code != (int)Key.Escape)
            {
                int other = WatchKeys.Rebind((Bind)waiting, code);
                if (other >= 0)
                {
                    captureHint.SetLocalized("⟦controls.taken⟧ " + ActionName(other) + "\n⟦controls.press⟧");
                    return;
                }
                RefreshBindings();
            }
            CancelBinding();
        }

        private void CancelBinding()
        {
            waiting = -1;
            if (captureLayer) captureLayer.gameObject.SetActive(false);
        }

        private void RefreshBindings()
        {
            for (int i = 0; i < bindingButtons.Length; i++)
                bindingButtons[i].GetComponentInChildren<Text>(true).SetLocalized(WatchKeys.Label((Bind)i));
            RefreshFogBinding();
            LocalizationManager.RefreshHints();
        }
    }
}
