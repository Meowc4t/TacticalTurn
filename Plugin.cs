using System.Collections;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using UnityEngine;

namespace Meowcat.TacticalTurn
{
    [BepInPlugin("Meowcat.TacticalTurn", "TacticalTurn", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource LogSource;

        // General
        public static ConfigEntry<bool> EnableMod;

        // Keybinds
        public static ConfigEntry<KeyboardShortcut> TurnRightKey;
        public static ConfigEntry<KeyboardShortcut> TurnLeftKey;

        // Feel & Timing
        public static ConfigEntry<float> TurnDuration;

        // Restrictions
        public static ConfigEntry<bool> AllowWhileSprinting;
        public static ConfigEntry<bool> CancelSprintOnTurn;
        public static ConfigEntry<bool> AllowWhileAiming;

        private bool _isTurning;

        private void Awake()
        {
            LogSource = Logger;

            InitConfiguration();

            LogSource.LogInfo("TacticalTurn loaded!");
        }

        private void InitConfiguration()
        {
            // General
            EnableMod = Config.Bind(
                "1. General",
                "Enable Mod",
                true,
                "Enables or disables TacticalTurn entirely."
            );

            // Keybinds
            TurnRightKey = Config.Bind(
                "2. Keybinds",
                "180 Turn Right Key",
                new KeyboardShortcut(KeyCode.Mouse3),
                "Keybind to trigger a 180-degree clockwise (right) turn."
            );

            TurnLeftKey = Config.Bind(
                "2. Keybinds",
                "180 Turn Left Key",
                new KeyboardShortcut(KeyCode.None),
                "Keybind to trigger a 180-degree counter-clockwise (left) turn."
            );

            // Feel & Timing
            TurnDuration = Config.Bind(
                "3. Feel",
                "Turn Duration (Seconds)",
                0.12f,
                new ConfigDescription(
                    "Time to complete the turn (0 = instant snap, 0.12 = fast tactical whip).",
                    new AcceptableValueRange<float>(0f, 0.5f)
                )
            );

            // Restrictions
            AllowWhileSprinting = Config.Bind(
                "4. Restrictions",
                "Allow While Sprinting",
                true,
                "Allow triggering the 180-degree turn while sprinting."
            );

            CancelSprintOnTurn = Config.Bind(
                "4. Restrictions",
                "Cancel Sprint on Turn",
                false,
                "If Allow While Sprinting is enabled, stop sprinting when executing the turn."
            );

            AllowWhileAiming = Config.Bind(
                "4. Restrictions",
                "Allow While Aiming (ADS)",
                false,
                "Allow triggering the 180-degree turn while aiming down sights."
            );
        }

        private void Update()
        {
            if (!EnableMod.Value || _isTurning)
                return;

            bool turnRight = IsShortcutTriggered(TurnRightKey.Value);
            bool turnLeft = IsShortcutTriggered(TurnLeftKey.Value);

            if (!turnRight && !turnLeft)
                return;

            var gameWorld = Singleton<GameWorld>.Instance;
            var player = gameWorld?.MainPlayer;

            if (CanExecuteTurn(player))
            {
                float directionMultiplier = turnRight ? 1f : -1f;
                StartCoroutine(PerformTurn(player, directionMultiplier));
            }
        }

        private static bool IsShortcutTriggered(KeyboardShortcut shortcut)
        {
            if (shortcut.MainKey == KeyCode.None || !Input.GetKeyDown(shortcut.MainKey))
                return false;

            foreach (KeyCode mod in shortcut.Modifiers)
            {
                if (!Input.GetKey(mod))
                    return false;
            }

            return true;
        }

        private static bool IsUiBlockingInput()
        {
            // Whenever inventory, looting, pause menu, F12 config manager, or console is open,
            // EFT unlocks the cursor and makes it visible.
            return Cursor.lockState != CursorLockMode.Locked || Cursor.visible;
        }

        private bool CanExecuteTurn(Player player)
        {
            if (player == null || player.MovementContext == null || player.HealthController == null || !player.HealthController.IsAlive)
                return false;

            // 1. Block when in inventory, loot screen, pause menu, F12 menu, or console
            if (IsUiBlockingInput())
                return false;

            // 2. Block when prone
            if (player.MovementContext.IsInPronePose)
                return false;

            // 3. Block during head freelook (HeadRotation is non-zero whenever head is turned independently)
            if (player.HeadRotation.sqrMagnitude > 0.01f)
                return false;

            // 4. Block during hands interactions (healing, surgery, consuming items)
            if (player.HandsController != null && player.HandsController.IsInInteraction())
                return false;

            // 5. Block during world/body lock states (breaching, door opening, stationary guns, planting)
            if (player.MovementContext.CurrentState != null)
            {
                switch (player.MovementContext.CurrentState.Name)
                {
                    case EPlayerState.BreachDoor:
                    case EPlayerState.DoorInteraction:
                    case EPlayerState.Stationary:
                    case EPlayerState.Plant:
                    case EPlayerState.Pickup:
                        return false;
                }
            }

            // --- Configurable Toggles ---

            // 4. Sprint check
            if (player.IsSprintEnabled)
            {
                if (!AllowWhileSprinting.Value)
                    return false;

                if (CancelSprintOnTurn.Value)
                    player.EnableSprint(false);
            }

            // 5. ADS check
            if (!AllowWhileAiming.Value && player.ProceduralWeaponAnimation != null && player.ProceduralWeaponAnimation.IsAiming)
                return false;

            return true;
        }

        private IEnumerator PerformTurn(Player player, float directionMultiplier)
        {
            _isTurning = true;
            float targetDelta = 180f * directionMultiplier;
            float duration = Mathf.Max(0f, TurnDuration.Value);

            if (duration <= 0.001f)
            {
                ApplyRotationStep(player, targetDelta);
            }
            else
            {
                float elapsed = 0f;
                float applied = 0f;

                while (elapsed < duration)
                {
                    if (player == null || player.MovementContext == null || !player.HealthController.IsAlive || IsUiBlockingInput() || player.MovementContext.IsInPronePose)
                    {
                        break;
                    }

                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                    float currentTarget = targetDelta * t;
                    float step = currentTarget - applied;
                    applied = currentTarget;

                    ApplyRotationStep(player, step);
                    yield return null;
                }
            }

            _isTurning = false;
        }

        private static void ApplyRotationStep(Player player, float deltaDegrees)
        {
            Vector2 rot = player.MovementContext.Rotation;
            rot.x = Mathf.Repeat(rot.x + deltaDegrees, 360f);
            player.MovementContext.Rotation = rot;
        }
    }
}