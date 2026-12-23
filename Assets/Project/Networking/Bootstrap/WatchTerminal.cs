using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    // Run before player and EventSystem so the toggle never reaches the scene.
    [DefaultExecutionOrder(-900)]
    internal sealed class WatchTerminal : MonoBehaviour
    {
        private readonly Dictionary<string, (string Usage, bool Cheat, Action<string[]> Run)> commands =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> history = new();
        private readonly Queue<string> log = new();
        private OperationsConsole owner;
        private TowerPlayerController player;
        private RectTransform overlay;
        private Text output, prompt, fps;
        private Keyboard keyboard;
        private string line = "", draft = "";
        private int index, frames, closedFrame = -1;
        private float elapsed;
        private bool cheats, savedVisible, changedScale;
        private float originalScale;
        private CursorLockMode savedLock;
        private GameObject selected;
        internal bool Open => overlay && overlay.gameObject.activeSelf;
        internal bool Blocks => Open || Time.frameCount == closedFrame;

        internal void Init(OperationsConsole ui, TowerPlayerController actor, RectTransform layer)
        {
            owner = ui;
            player = actor;
            overlay = layer;
            var panel = Panel(layer, "Console", new Vector2(.5f, .5f), Vector2.zero, new Vector2(944, 442));
            Label(panel, "THE LAST WATCH   /   DEVELOPER CONSOLE", new Rect(22, 12, 540, 30), 18, Accent);
            MonoLabel(panel, "Tab   ↑ ↓   Enter   Esc", new Rect(570, 12, 350, 30), 15, Muted, TextAnchor.MiddleRight);
            Divider(panel, Vector2.up, new Vector2(22, -52), 900);
            output = MonoLabel(panel, "", new Rect(22, 62, 900, 304), 15, Ink, TextAnchor.LowerLeft);
            Divider(panel, Vector2.up, new Vector2(22, -382), 900);
            prompt = MonoLabel(panel, "", new Rect(22, 392, 900, 34), 17, Accent);
            fps = MonoLabel(layer.parent, "", new Rect(14, 10, 150, 32), 16, Success);
            fps.enabled = false;
            layer.gameObject.SetActive(false);
            Register("help", false, a => Write(string.Join("\n", commands.Values.Select(c => c.Usage + (c.Cheat ? "   [sv_cheats]" : "")))));
            Register("clear", false, a => { log.Clear(); output.text = ""; });
            Register("fps", false, a => fps.enabled = !fps.enabled);
            Register("sv_cheats 0|1", false, a =>
            {
                if (a[1] == "0") ResetCheats();
                else if (a[1] != "1") Write("Usage: sv_cheats 0|1");
                else if (!owner.Solo) Write("Solo only");
                else cheats = true;
                Write(cheats ? "sv_cheats = 1" : "sv_cheats = 0");
            });
            Register("noclip", true, a =>
            {
                if (!player.Flying && !CanMove()) return;
                player.SetFlight(!player.Flying);
                Write(player.Flying ? "noclip ON   WASD / Space / Ctrl / Shift" : "noclip OFF");
            });
            Register("pos", false, a => Write(player.transform.position.ToString("F2")));
            Register("timescale <0.1..4>", true, a =>
            {
                if (!Number(a[1], out float scale) || scale < .1f || scale > 4) { Write("Range: 0.1..4"); return; }
                if (!changedScale) originalScale = owner.SimulationRate;
                changedScale = true;
                owner.SimulationRate = scale;
                Write("timescale = " + scale);
            });
            Register("teleport <x> <y> <z>", true, a =>
            {
                if (!CanMove()) return;
                if (!Number(a[1], out float x) || !Number(a[2], out float y) || !Number(a[3], out float z) ||
                    !player.TryWarp(new Vector3(x, y, z))) Write("Invalid or obstructed destination");
                else Write("OK");
            });
            Write("Type help for commands.");
        }

        private bool CanMove()
        {
            if (player.IsWalking && !player.IsInterfaceOpen && !player.IsUsingBinoculars && !player.IsOperatingSwitch) return true;
            Write("Return to walking mode first (leave desk / close menus).");
            return false;
        }

        private static bool Number(string text, out float value)
        {
            value = 0;
            if (!IngameDebugConsole.DebugLogConsole.ParseFloat(text, out object result)) return false;
            value = (float)result;
            return float.IsFinite(value) && Mathf.Abs(value) <= 100000;
        }

        private void Register(string usage, bool cheat, Action<string[]> action) =>
            commands.Add(usage.Split(' ')[0], (usage, cheat, action));

        internal void Execute(string input)
        {
            string[] args = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (args.Length == 0) return;
            Write("> " + input);
            if (!commands.TryGetValue(args[0], out var cmd)) Write("Unknown command. Type help.");
            else if (args.Length != cmd.Usage.Split(' ').Length) Write("Usage: " + cmd.Usage);
            else if (cmd.Cheat && (!cheats || !owner.Solo)) Write("Requires sv_cheats 1 (solo)");
            else cmd.Run(args);
        }

        private void OnEnable() => Application.logMessageReceived += Receive;
        private void OnDisable()
        {
            Application.logMessageReceived -= Receive;
            if (Open) Close();
            ResetCheats();
        }

        internal void ResetCheats()
        {
            cheats = false;
            if (player && player.Flying) player.SetFlight(false);
            if (changedScale && owner) owner.SimulationRate = originalScale;
            changedScale = false;
        }

        private void Receive(string message, string trace, LogType type) => Write("[" + type + "] " + message);
        private void Write(string message)
        {
            foreach (var lineText in message.Split('\n').Take(14))
            {
                var row = lineText.TrimEnd('\r');
                log.Enqueue(row.Length > 92 ? row.Substring(0, 89) + "..." : row);
                if (log.Count > 14) log.Dequeue();
            }
            if (Open) output.text = string.Join("\n", log);
        }

        private void Type(char c)
        {
            if (char.IsControl(c) || line.Length >= 80) return;
            line += c;
        }

        private void Close()
        {
            if (keyboard != null) keyboard.onTextInput -= Type;
            keyboard = null;
            overlay.gameObject.SetActive(false);
            closedFrame = Time.frameCount;
            Cursor.lockState = savedLock;
            Cursor.visible = savedVisible;
            if (selected && selected.activeInHierarchy && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(selected);
        }

        private void Update()
        {
            if (!owner) return;
            if (owner.Capturing)
            {
                owner.ReadBinding();
                closedFrame = Time.frameCount;
                return;
            }
            if (cheats && (!owner.Solo || !owner.TerminalEnabled)) ResetCheats();
            if (fps.enabled) frames++;
            if (fps.enabled && (elapsed += Time.unscaledDeltaTime) >= .4f)
            {
                fps.text = $"{frames / elapsed:F0} FPS";
                elapsed = frames = 0;
            }
            var k = Keyboard.current;
            if (Open && (k != keyboard || k.escapeKey.wasPressedThisFrame || !owner.TerminalEnabled)) { Close(); return; }
            if (k == null) return;
            if (WatchKeys.Down(Bind.Console) && owner.TerminalEnabled && (Open || owner.CanOpenTerminal))
            {
                if (Open) { Close(); return; }
                savedLock = Cursor.lockState;
                savedVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                selected = EventSystem.current?.currentSelectedGameObject;
                EventSystem.current?.SetSelectedGameObject(null);
                overlay.SetAsLastSibling();
                overlay.gameObject.SetActive(true);
                output.text = string.Join("\n", log);
                keyboard = k;
                keyboard.onTextInput += Type;
                index = history.Count;
                line = draft = "";
                prompt.text = "> _";
                return;
            }
            if (!Open) return;
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
            {
                if (line.Trim().Length > 0)
                {
                    Execute(line.Trim());
                    history.Add(line);
                    if (history.Count > 64) history.RemoveAt(0);
                }
                index = history.Count;
                line = draft = "";
            }
            else if (k.backspaceKey.wasPressedThisFrame && line.Length > 0) line = line[..^1];
            else if (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)
            {
                if (index == history.Count) draft = line;
                index = Mathf.Clamp(index + (k.upArrowKey.wasPressedThisFrame ? -1 : 1), 0, history.Count);
                line = index == history.Count ? draft : history[index];
            }
            else if (k.tabKey.wasPressedThisFrame)
            {
                var matches = commands.Keys.Where(n => n.StartsWith(line, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matches.Length == 1) line = matches[0] + " ";
                else Write(string.Join("  ", matches));
            }
            prompt.text = "> " + line + "_";
        }
    }
}
