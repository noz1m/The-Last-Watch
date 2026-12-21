using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TheLastWatch.Networking.Bootstrap
{
    internal enum Bind
    {
        Forward, Backward, Left, Right, Run, Jump, Use, Flashlight, View, Pause,
        Monitor, Spotlights, Fog, Journal, Radio, Status, Power, Receiver, Descend, Console
    }

    internal static class WatchKeys
    {
        // Positive values are Input System physical keys, -1..-5 are mouse buttons.
        private static readonly Key[] Defaults =
        {
            Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.Space, Key.E, Key.U, Key.V, Key.Escape,
            Key.Q, Key.K, Key.M, Key.Tab, Key.R, Key.Y, Key.Z, Key.T, Key.LeftCtrl, Key.Backquote
        };
        private static readonly int[] codes = new int[Defaults.Length];
        private static readonly string[] labels = new string[Defaults.Length];
        internal static int Count => codes.Length;
        private static string Preference(int i) => "Watch.Key." + (Bind)i;

        static WatchKeys() => Load();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Load()
        {
            for (int i = 0; i < Count; i++)
            {
                int code = PlayerPrefs.GetInt(Preference(i), (int)Defaults[i]);
                if (!(code >= -5 && code < 0 || code > 0 && Enum.IsDefined(typeof(Key), code)) ||
                    Array.IndexOf(codes, code, 0, i) >= 0 || (code == (int)Key.Escape && i != (int)Bind.Pause))
                {
                    for (int j = 0; j < Count; j++) Assign(j, (int)Defaults[j]);
                    return;
                }
                Assign(i, code);
            }
        }

        private static void Assign(int i, int code)
        {
            codes[i] = code;
            labels[i] = code < 0 ? "Mouse " + -code : (Key)code switch
            {
                Key.Backquote => "`", Key.LeftShift => "L Shift", Key.RightShift => "R Shift",
                Key.LeftCtrl => "L Ctrl", Key.RightCtrl => "R Ctrl", Key.Escape => "Esc",
                _ => ((Key)code).ToString()
            };
        }

        internal static string Label(Bind action) => labels[(int)action];
        internal static string Hint(string key) => key switch
        {
            "E" => Label(Bind.Use), "K" => Label(Bind.Spotlights), "T" => Label(Bind.Receiver),
            "Z" => Label(Bind.Power), "Y" => Label(Bind.Status), "R" => Label(Bind.Radio),
            "Q" => Label(Bind.Monitor), "U" => Label(Bind.Flashlight), "V" => Label(Bind.View),
            "Esc" => Label(Bind.Pause),
            "W A S D" => $"{Label(Bind.Forward)} {Label(Bind.Left)} {Label(Bind.Backward)} {Label(Bind.Right)}",
            _ => key
        };
        internal static bool IsPrimaryClick(Bind action) => codes[(int)action] == -1;

        internal static int Rebind(Bind action, int code)
        {
            int i = (int)action;
            int other = Array.IndexOf(codes, code);
            if (other >= 0 && other != i) return other;
            Assign(i, code);
            PlayerPrefs.SetInt(Preference(i), code);
            PlayerPrefs.Save();
            return -1;
        }

        internal static void Reset()
        {
            for (int i = 0; i < Count; i++) PlayerPrefs.DeleteKey(Preference(i));
            Load();
            PlayerPrefs.Save();
        }

        private static ButtonControl Control(int code)
        {
            var mouse = Mouse.current;
            return code switch
            {
                -1 => mouse?.leftButton, -2 => mouse?.rightButton, -3 => mouse?.middleButton,
                -4 => mouse?.backButton, -5 => mouse?.forwardButton, _ => Keyboard.current?[(Key)code]
            };
        }

        internal static string Path(Bind action)
        {
            int code = codes[(int)action];
            return code switch
            {
                -1 => "<Mouse>/leftButton", -2 => "<Mouse>/rightButton", -3 => "<Mouse>/middleButton",
                -4 => "<Mouse>/backButton", -5 => "<Mouse>/forwardButton",
                _ => "<Keyboard>/" + (Control(code)?.name ?? ((Key)code).ToString())
            };
        }

        internal static bool Down(Bind action) => Control(codes[(int)action])?.wasPressedThisFrame == true;
        internal static bool Held(Bind action)
        {
            int code = codes[(int)action];
            if (Control(code)?.isPressed == true) return true;
            // Preserve arrow and right-modifier alternatives until explicitly bound.
            if (code != (int)Defaults[(int)action]) return false;
            Key alt = action switch
            {
                Bind.Forward => Key.UpArrow, Bind.Backward => Key.DownArrow,
                Bind.Left => Key.LeftArrow, Bind.Right => Key.RightArrow,
                Bind.Run => Key.RightShift, Bind.Descend => Key.RightCtrl, _ => Key.None
            };
            return alt != Key.None && Array.IndexOf(codes, (int)alt) < 0 && Control((int)alt)?.isPressed == true;
        }

        internal static Vector2 Movement => new(
            (Held(Bind.Right) ? 1 : 0) - (Held(Bind.Left) ? 1 : 0),
            (Held(Bind.Forward) ? 1 : 0) - (Held(Bind.Backward) ? 1 : 0));

        internal static int Capture()
        {
            if (Keyboard.current != null)
                foreach (var key in Keyboard.current.allKeys)
                    if (key.wasPressedThisFrame) return (int)key.keyCode;
            for (int i = -1; i >= -5; i--)
                if (Control(i)?.wasPressedThisFrame == true) return i;
            return 0;
        }
    }
}
