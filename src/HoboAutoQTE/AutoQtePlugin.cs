using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UI;
using UnityEngine;
using MiniGameResult = UI.MiniGameContent.Result;

namespace HoboAutoQTE;

/// <summary>
/// Makes every bar/QTE skill check in Hobo: Tough Life succeed. The original
/// judgement routine is skipped entirely while enabled; press F8 to toggle at
/// runtime.
///
/// NOTE: In 1.20.010 the native getFieldAtPosition only returns good (3) or
/// bad (1). "excellent" exists in the enum but is no longer produced or handled
/// by the minigame listeners (returning it makes bin QTE a no-op), so success
/// must be forced with Result.good.
/// </summary>
[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class AutoQtePlugin : BasePlugin
{
    public const string PluginGuid = "com.dsh.hobotoughlife.autoqte";
    public const string PluginName = "Hobo Auto QTE Success";
    public const string PluginVersion = "1.0.1";

    internal static new ManualLogSource Log = null!;
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<KeyboardShortcut> ToggleKey = null!;

    private Harmony? _harmony;
    private static bool _firstResultLogged;

    public override void Load()
    {
        Log = base.Log;

        Enabled = Config.Bind(
            "General",
            "Enabled",
            true,
            "Force every timing/QTE skill check to succeed (the same Good result the green field produces). Toggle in-game with ToggleKey.");
        ToggleKey = Config.Bind(
            "General",
            "ToggleKey",
            new KeyboardShortcut(KeyCode.F8),
            "Hotkey that switches automatic QTE success on or off while playing.");

        try
        {
            var target = AccessTools.Method(
                typeof(MiniGameFieldGenerator),
                nameof(MiniGameFieldGenerator.getFieldAtPosition),
                new[] { typeof(int) });

            if (target == null)
            {
                Log.LogError("[AutoQTE] Could not find UI.MiniGameFieldGenerator.getFieldAtPosition(int). No patch was applied.");
                return;
            }

            var prefix = typeof(AutoQtePlugin).GetMethod(
                nameof(ForceSuccessPrefix),
                BindingFlags.Static | BindingFlags.NonPublic);

            if (prefix == null)
            {
                Log.LogError("[AutoQTE] Prefix method was not found. No patch was applied.");
                return;
            }

            _harmony = new Harmony(PluginGuid);
            _harmony.Patch(target, prefix: new HarmonyMethod(prefix));

            Log.LogInfo($"[AutoQTE] Patched {target.DeclaringType?.FullName}.{target.Name}({string.Join(", ", Array.ConvertAll(target.GetParameters(), p => p.ParameterType.Name))}).");
            Log.LogInfo($"[AutoQTE] Auto-success is {(Enabled.Value ? "ON" : "OFF")}. Press {ToggleKey.Value} to toggle.");

            try
            {
                ClassInjector.RegisterTypeInIl2Cpp<AutoQteKeyHandler>();
                AddComponent<AutoQteKeyHandler>();
                Log.LogInfo("[AutoQTE] Hotkey component registered.");
            }
            catch (Exception ex)
            {
                Log.LogWarning("[AutoQTE] Could not register the hotkey component; the patch itself is still active. " + ex);
            }
        }
        catch (Exception ex)
        {
            Log.LogError("[AutoQTE] Failed to initialize: " + ex);
        }
    }

    /// <summary>
    /// When enabled, skips the original field lookup and supplies the successful
    /// result used by this game version. Returning true when disabled lets the
    /// original game code run.
    /// </summary>
    private static bool ForceSuccessPrefix(ref MiniGameResult __result)
    {
        if (!Enabled.Value)
            return true;

        // 1.20.010: green-field success is "good" (3). The unused "excellent"
        // (4) value falls into a no-op/default branch in the QTE listeners.
        __result = MiniGameResult.good;

        if (!_firstResultLogged)
        {
            _firstResultLogged = true;
            Log.LogInfo("[AutoQTE] First QTE judgement forced to Good (success). Auto-success is working.");
        }

        return false;
    }
}

/// <summary>
/// Small injected Unity component that polls the configured toggle hotkey.
/// </summary>
public sealed class AutoQteKeyHandler : MonoBehaviour
{
    private void Update()
    {
        try
        {
            if (!AutoQtePlugin.ToggleKey.Value.IsDown())
                return;

            AutoQtePlugin.Enabled.Value = !AutoQtePlugin.Enabled.Value;
            AutoQtePlugin.Log.LogInfo(
                $"[AutoQTE] Auto-success switched {(AutoQtePlugin.Enabled.Value ? "ON" : "OFF")} with {AutoQtePlugin.ToggleKey.Value}.");
        }
        catch (Exception ex)
        {
            AutoQtePlugin.Log.LogError("[AutoQTE] Hotkey handler error: " + ex);
            enabled = false;
        }
    }
}
