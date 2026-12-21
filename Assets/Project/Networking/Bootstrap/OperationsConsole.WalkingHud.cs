using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// The walking HUD: nothing on screen by default. A key prompt appears only next to something usable,
    /// the controls fade in briefly when the player starts walking, and radio lines arrive as short toasts.
    /// </summary>
    public sealed partial class OperationsConsole
    {
        private const float PromptHeight = 40f, PromptKeySize = 28f;
        private const float WalkingPromptY = 96f, StackedPromptY = 144f, SeatedPromptY = -16f;
        private const float HintSeconds = 6f, ToastSeconds = 6f, FadeSeconds = .3f;
        private const int HintShowsPerLaunch = 3;
        private const float ToastWidth = 380f, ToastHeight = 76f, ToastBodyTop = 30f;

        private static readonly (string Key, string Action)[] WalkingHintKeys =
        {
            ("W A S D", "⟦controls.move⟧"), ("U", "⟦controls.flashlight⟧"), ("V", "⟦controls.view⟧"), ("Esc", "⟦controls.back⟧")
        };

        private Text deskKey, deskAction;
        private CanvasGroup walkingHints, radioToast;
        private Text toastFrom, toastBody;
        private float hintsUntil, toastUntil;
        private int hintShows, toastSerial;
        private bool walkingSeen;

        /// <summary>A pill with a key cap and the action it triggers; <see cref="SetKeyPrompt"/> sizes it to its text.</summary>
        private static (RectTransform Pill, Text Key, Text Action) KeyPrompt(Transform parent, string name, Vector2 anchor, Vector2 position)
        {
            // Opaque on purpose: monitor captions and foliage behind a translucent pill compete with its text.
            var pill = Card(parent, name, anchor, position, new Vector2(200, PromptHeight), Surface, BorderFocus, Spacing.RadiusMenu);
            var cap = Card(pill, "Key", Vector2.up, new Vector2(Spacing.S, -(PromptHeight - PromptKeySize) * .5f),
                new Vector2(PromptKeySize, PromptKeySize), SurfaceElevated, BorderFocus, Spacing.RadiusMonitor);
            var key = MonoLabel(cap, "", new Rect(0, 0, PromptKeySize, PromptKeySize), TypeScale.Body, Ink, TextAnchor.MiddleCenter, true);
            var action = Label(pill, "", new Rect(0, 0, 160, PromptHeight), TypeScale.BodyLarge, Ink);
            action.resizeTextForBestFit = false;
            action.horizontalOverflow = HorizontalWrapMode.Overflow;
            action.gameObject.name = "Action";
            return (pill, key, action);
        }

        // Resolved text each prompt was last laid out for: measuring preferredWidth generates the text again
        // and resizing marks the canvas for a rebuild, so an unchanged prompt is left as it is.
        private readonly Dictionary<Text, (string Key, string Action)> promptLayout = new();

        private void SetKeyPrompt(Text key, Text action, string keyText, string actionText)
        {
            key.SetLocalized(WatchKeys.Hint(keyText));
            action.SetLocalized(actionText);
            if (promptLayout.TryGetValue(action, out var laidOut) && laidOut.Key == key.text && laidOut.Action == action.text)
                return;
            promptLayout[action] = (key.text, action.text);
            var cap = (RectTransform)key.transform.parent;
            var capWidth = Mathf.Max(PromptKeySize, key.preferredWidth + Spacing.S * 2);
            cap.sizeDelta = new Vector2(capWidth, PromptKeySize);
            ((RectTransform)key.transform).sizeDelta = cap.sizeDelta;
            var left = Spacing.S + capWidth + Spacing.M;
            var actionRect = (RectTransform)action.transform;
            actionRect.anchoredPosition = new Vector2(left, 0);
            actionRect.sizeDelta = new Vector2(action.preferredWidth, PromptHeight);
            ((RectTransform)cap.parent).sizeDelta = new Vector2(left + action.preferredWidth + Spacing.L, PromptHeight);
        }

        private void BuildWalkingHud(RectTransform parent)
        {
            (deskPrompt, deskKey, deskAction) = KeyPrompt(parent, "Desk interaction prompt", LowerCenter, new Vector2(0, WalkingPromptY));
            deskPrompt.gameObject.SetActive(false);

            (devicePrompt, deviceKey, deviceAction) = KeyPrompt(parent, "⟦operationsConsole.device_hint⟧", LowerCenter, new Vector2(0, WalkingPromptY));
            devicePrompt.gameObject.SetActive(false);

            // Controls reminder: plain key caps, not buttons, so nothing on screen competes with the world.
            var hints = KeyHints(parent, "Walking hints", Vector2.zero, new Vector2(Spacing.Xl, Spacing.Xl), WalkingHintKeys, Ink, shadow: true);
            walkingHints = hints.gameObject.AddComponent<CanvasGroup>();
            walkingHints.blocksRaycasts = walkingHints.interactable = false;
            walkingHints.alpha = 0;
            hints.gameObject.SetActive(false);

            // Radio toast: who is speaking on the first line, what they said below; fades away on its own.
            var toast = Card(parent, "⟦operationsConsole.radio_message⟧", Vector2.up, new Vector2(Spacing.Xl, -Spacing.Xl),
                new Vector2(ToastWidth, ToastHeight), Surface, BorderSubtle, Spacing.RadiusMenu);
            var stripe = Rect(toast, "Accent", Vector2.zero, Vector2.zero, new Vector2(3, 0));
            stripe.anchorMax = Vector2.up; // full height, whatever height the message needs
            var stripeImage = stripe.gameObject.AddComponent<Image>();
            stripeImage.color = Accent;
            stripeImage.raycastTarget = false;
            StatusDot(toast, "On air", Vector2.up, new Vector2(Spacing.L, -15), 8, Accent);
            toastFrom = Label(toast, "", new Rect(Spacing.L + 16, 8, ToastWidth - 48, 22), TypeScale.Caption, Muted,
                TextAnchor.MiddleLeft, FontRole.SemiBold);
            toastFrom.gameObject.name = "From";
            toastBody = Label(toast, "", new Rect(Spacing.L, ToastBodyTop, ToastWidth - Spacing.L * 2, 40), TypeScale.Body, Ink, TextAnchor.UpperLeft);
            toastBody.resizeTextForBestFit = false;
            toastBody.gameObject.name = "Body";
            radioToast = toast.gameObject.AddComponent<CanvasGroup>();
            radioToast.blocksRaycasts = radioToast.interactable = false;
            toast.gameObject.SetActive(false);
            toastSerial = radio.MessageSerial;
        }

        /// <summary>Shows the latest radio line as a toast, even when it was shown before (the receiver's "replay").</summary>
        private void ShowRadioToast()
        {
            toastSerial = radio.MessageSerial;
            var from = radio.LatestFrom;
            toastFrom.SetLocalized(string.IsNullOrEmpty(from) ? "⟦hud.radio⟧" : "⟦hud.radio⟧ · " + from);
            toastBody.SetLocalized(radio.LatestBody);
            // Fit the card to the message: one line stays compact, a long report grows downward.
            var bodyHeight = Mathf.Ceil(toastBody.preferredHeight);
            ((RectTransform)toastBody.transform).sizeDelta = new Vector2(ToastWidth - Spacing.L * 2, bodyHeight);
            ((RectTransform)radioToast.transform).sizeDelta = new Vector2(ToastWidth, ToastBodyTop + bodyHeight + Spacing.M);
            radioToast.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + ToastSeconds;
        }

        private void UpdateWalkingHud()
        {
            // Key prompt for the desk: sit down while walking; stand up from the overview of both monitors.
            // A focused monitor has its own "stand up" control, so a second prompt there would only cover its header.
            var walkingNearDesk = player.CanUseDesk;
            var seatedPrompt = !player.IsWalking && choosingMonitor;
            var showDesk = !InMenu && !WorkspaceOpen && (walkingNearDesk || seatedPrompt);
            deskPrompt.gameObject.SetActive(showDesk);
            if (showDesk)
            {
                SetKeyPrompt(deskKey, deskAction, "E", walkingNearDesk ? "⟦hud.sit_at_desk⟧" : "⟦hud.stand_up⟧");
                var seated = !walkingNearDesk;
                deskPrompt.anchorMin = deskPrompt.anchorMax = deskPrompt.pivot = seated ? new Vector2(.5f, 1) : LowerCenter;
                deskPrompt.anchoredPosition = new Vector2(0, seated ? SeatedPromptY
                    : devicePrompt.gameObject.activeSelf ? StackedPromptY : WalkingPromptY);
            }

            // Controls reminder: fades in when walking starts (shift start or leaving the desk), a few times per launch.
            var walking = player.IsWalking && !lobby.gameObject.activeSelf;
            if (walking && !walkingSeen && hintShows < HintShowsPerLaunch)
            {
                hintShows++;
                hintsUntil = Time.unscaledTime + HintSeconds;
            }
            walkingSeen = walking;
            var showHints = walking && !InMenu && !player.IsUsingBinoculars && Time.unscaledTime < hintsUntil;
            Fade(walkingHints, showHints, hintsUntil);

            // Radio: every new line becomes a toast; menus hold it back until they close.
            if (radio.MessageSerial != toastSerial && !InMenu) ShowRadioToast();
            Fade(radioToast, !InMenu && Time.unscaledTime < toastUntil, toastUntil);
            // Walking: top left, clear of the key prompt. Seated: bottom right, the one corner both monitors keep free.
            if (radioToast.gameObject.activeSelf)
            {
                var toast = (RectTransform)radioToast.transform;
                var seated = !player.IsWalking;
                toast.anchorMin = toast.anchorMax = toast.pivot = seated ? Vector2.right : Vector2.up;
                toast.anchoredPosition = seated ? new Vector2(-Spacing.Xl, Spacing.Xl) : new Vector2(Spacing.Xl, -Spacing.Xl);
            }
        }

        /// <summary>Appears at once, then fades out over the last <see cref="FadeSeconds"/> before <paramref name="until"/>.</summary>
        private static void Fade(CanvasGroup group, bool visible, float until)
        {
            if (!visible)
            {
                group.alpha = 0;
                if (group.gameObject.activeSelf) group.gameObject.SetActive(false);
                return;
            }
            if (!group.gameObject.activeSelf) group.gameObject.SetActive(true);
            group.alpha = Mathf.Clamp01((until - Time.unscaledTime) / FadeSeconds);
        }
    }
}
