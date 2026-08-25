using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.Mono;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HowToFishSettingsMod
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "local.howtofish.settingsmod";
        public const string PluginName = "How to Fish Settings Mod";
        public const string PluginVersion = "2.2.0";

        internal static Plugin Instance;
        internal static bool SlotRollInProgress;

        internal static ConfigEntry<float> WeaponDamageMultiplier;
        internal static ConfigEntry<bool> ShowCrosshair;
        internal static ConfigEntry<bool> InfiniteAmmo;
        internal static ConfigEntry<bool> NoRecoil;
        internal static ConfigEntry<bool> NoSpread;
        internal static ConfigEntry<bool> FullAuto;
        internal static ConfigEntry<float> FireRateMultiplier;
        internal static ConfigEntry<bool> InfiniteHealth;
        internal static ConfigEntry<bool> KeepFullness;
        internal static ConfigEntry<float> DefenseMultiplier;
        internal static ConfigEntry<float> WalkSpeedMultiplier;
        internal static ConfigEntry<float> SprintSpeedMultiplier;
        internal static ConfigEntry<float> JumpForceMultiplier;
        internal static ConfigEntry<float> GameSpeedMultiplier;
        internal static ConfigEntry<bool> FlyMode;
        internal static ConfigEntry<float> FlySpeed;
        internal static ConfigEntry<bool> AlwaysDripFish;
        internal static ConfigEntry<bool> InstantCatch;
        internal static ConfigEntry<bool> NoFishAttack;
        internal static ConfigEntry<bool> FishNeverEscapes;
        internal static ConfigEntry<float> FishWeightMultiplier;
        internal static ConfigEntry<bool> AlwaysWinRoulette;
        internal static ConfigEntry<bool> AlwaysBestSlotPrize;
        internal static ConfigEntry<bool> UnlimitedBossTime;
        internal static ConfigEntry<bool> NoBaitConsumption;
        internal static ConfigEntry<float> ReelSpeedMultiplier;
        internal static ConfigEntry<float> CastForceMultiplier;
        internal static ConfigEntry<float> MaxLineLengthMultiplier;
        internal static ConfigEntry<float> BoatSpeedMultiplier;
        internal static ConfigEntry<float> MonsterHeadScale;
        internal static ConfigEntry<bool> ShowPanelAtStartup;
        internal static ConfigEntry<KeyCode> PanelHotkey;
        internal static ConfigEntry<int> AddMoneyAmount;

        private Harmony harmony;
        private bool panelVisible;
        private float nextRefreshTime;
        private float originalTimeScale;
        private Rigidbody flyingRigidbody;
        private PlayerMovement flyingMovement;
        private bool flyingWasKinematic;
        private bool flyingUsedGravity;
        private bool flyingMovementEnabled;
        private bool cursorCaptured;
        private bool previousCursorVisible;
        private CursorLockMode previousCursorLock;

        private readonly Dictionary<PlayerMovement, MovementBaseline> movementBaselines = new Dictionary<PlayerMovement, MovementBaseline>();
        private readonly Dictionary<FishingRod, RodBaseline> rodBaselines = new Dictionary<FishingRod, RodBaseline>();
        private readonly Dictionary<Boat, BoatBaseline> boatBaselines = new Dictionary<Boat, BoatBaseline>();
        private readonly Dictionary<Weapon, WeaponBaseline> weaponBaselines = new Dictionary<Weapon, WeaponBaseline>();
        private readonly Dictionary<BaitInfo, BaitBaseline> baitBaselines = new Dictionary<BaitInfo, BaitBaseline>();
        private readonly Dictionary<Transform, Vector3> creatureHeadBaselines = new Dictionary<Transform, Vector3>();

        private static readonly FieldInfo WalkSpeedField = AccessTools.Field(typeof(PlayerMovement), "_walkSpeed");
        private static readonly FieldInfo SprintSpeedField = AccessTools.Field(typeof(PlayerMovement), "_sprintSpeed");
        private static readonly FieldInfo JumpForceField = AccessTools.Field(typeof(PlayerMovement), "_jumpForce");
        private static readonly FieldInfo ReelSpeedField = AccessTools.Field(typeof(FishingRod), "_holdReelSpeed");
        private static readonly FieldInfo CastForceField = AccessTools.Field(typeof(FishingRod), "_lineThrowSpeed");
        private static readonly FieldInfo MaxLineLengthField = AccessTools.Field(typeof(FishingRod), "_maxLineLength");
        private static readonly FieldInfo BoatMaxVelocityField = AccessTools.Field(typeof(Boat), "_maxVelocity");
        private static readonly FieldInfo WeaponSpreadField = AccessTools.Field(typeof(Weapon), "_spread");
        private static readonly FieldInfo WeaponFullAutoField = AccessTools.Field(typeof(Weapon), "_fullAuto");
        private static readonly FieldInfo WeaponShotDelayField = AccessTools.Field(typeof(Weapon), "_timeBetweenShots");
        private static readonly FieldInfo BaitCatchTimeField = AccessTools.Field(typeof(BaitInfo), "_catchTimeMinMax");
        private static readonly FieldInfo BaitLossChanceField = AccessTools.Field(typeof(BaitInfo), "_lostOnBaitChance");

        private void Awake()
        {
            Instance = this;
            originalTimeScale = Time.timeScale;

            WeaponDamageMultiplier = BindFloat("01 Weapon", "DamageMultiplier", 1f, 0f, 100f, "Weapon damage multiplier.");
            ShowCrosshair = Config.Bind("01 Weapon", "ShowCrosshair", false, "Draw a crosshair in the center of the screen.");
            InfiniteAmmo = Config.Bind("01 Weapon", "InfiniteAmmo", false, "Never run out of ammunition and never reload.");
            NoRecoil = Config.Bind("01 Weapon", "NoRecoil", false, "Disable camera, model and tool recoil.");
            NoSpread = Config.Bind("01 Weapon", "NoSpread", false, "Set firearm spread to zero.");
            FullAuto = Config.Bind("01 Weapon", "FullAuto", false, "Make all firearms automatic.");
            FireRateMultiplier = BindFloat("01 Weapon", "FireRateMultiplier", 1f, 0.1f, 100f, "Fire rate multiplier.");

            InfiniteHealth = Config.Bind("02 Vitals", "InfiniteHealth", false, "Prevent all player damage.");
            KeepFullness = Config.Bind("02 Vitals", "KeepFullness", false, "Prevent fullness from decreasing.");
            DefenseMultiplier = BindFloat("02 Vitals", "DefenseMultiplier", 1f, 0.01f, 100f, "Incoming damage is divided by this value.");

            WalkSpeedMultiplier = BindFloat("03 Movement", "WalkSpeedMultiplier", 1f, 0f, 100f, "Walking speed multiplier.");
            SprintSpeedMultiplier = BindFloat("03 Movement", "SprintSpeedMultiplier", 1f, 0f, 100f, "Sprinting speed multiplier.");
            JumpForceMultiplier = BindFloat("03 Movement", "JumpForceMultiplier", 1f, 0f, 100f, "Jump force multiplier.");
            GameSpeedMultiplier = BindFloat("03 Movement", "GameSpeedMultiplier", 1f, 0.05f, 20f, "Unity game time multiplier.");
            FlyMode = Config.Bind("03 Movement", "FlyMode", false, "Enable free flight. W/A/S/D, Space and Left Ctrl move.");
            FlySpeed = BindFloat("03 Movement", "FlySpeed", 12f, 0.1f, 100f, "Free-flight speed.");

            AlwaysDripFish = Config.Bind("04 Fishing", "AlwaysDripFish", false, "Every creature caught by a rod is the rare Drip variant.");
            InstantCatch = Config.Bind("04 Fishing", "InstantCatch", false, "Set the underwater catch timer to zero.");
            NoFishAttack = Config.Bind("04 Fishing", "NoFishAttack", false, "Disable NPC damage and common fish attack actions.");
            FishNeverEscapes = Config.Bind("04 Fishing", "FishNeverEscapes", false, "Do not release a hooked fish after the bait stays above water.");
            FishWeightMultiplier = BindFloat("04 Fishing", "FishWeightMultiplier", 1f, 0.01f, 100f, "Displayed and valued creature weight multiplier.");
            ReelSpeedMultiplier = BindFloat("04 Fishing", "ReelSpeedMultiplier", 1f, 0f, 100f, "Line reeling speed multiplier.");
            CastForceMultiplier = BindFloat("04 Fishing", "CastForceMultiplier", 1f, 0f, 100f, "Rod line throw force multiplier.");
            MaxLineLengthMultiplier = BindFloat("04 Fishing", "MaxLineLengthMultiplier", 1f, 0f, 100f, "Maximum fishing line length multiplier.");
            NoBaitConsumption = Config.Bind("04 Fishing", "NoBaitConsumption", false, "Do not consume owned bait after fishing.");

            BoatSpeedMultiplier = BindFloat("05 World", "BoatSpeedMultiplier", 1f, 0f, 100f, "Boat maximum speed multiplier.");
            MonsterHeadScale = BindFloat("05 World", "MonsterHeadScale", 1f, 0.05f, 3f, "Visual scale of detected creature head bones.");
            AlwaysWinRoulette = Config.Bind("05 World", "AlwaysWinRoulette", false, "Force the roulette result to the selected color.");
            AlwaysBestSlotPrize = Config.Bind("05 World", "AlwaysBestSlotPrize", false, "Force slot-machine skin rolls to Legendary rarity.");
            UnlimitedBossTime = Config.Bind("05 World", "UnlimitedBossTime", false, "Prevent an active boss from despawning because its timer expired.");

            PanelHotkey = Config.Bind("00 UI", "PanelHotkey", KeyCode.F10, "Hotkey used to open or close the trainer panel.");
            ShowPanelAtStartup = Config.Bind("00 UI", "ShowPanelAtStartup", false, "Show the trainer panel when the game starts.");
            AddMoneyAmount = Config.Bind("06 Actions", "AddMoneyAmount", 1000, "Amount added by the panel button.");
            panelVisible = ShowPanelAtStartup.Value;

            harmony = new Harmony(PluginGuid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            StartCoroutine(RefreshBaitSettings());
            Logger.LogInfo(PluginName + " " + PluginVersion + " loaded. Press " + PanelHotkey.Value + " for the panel.");
        }

        private ConfigEntry<float> BindFloat(string section, string key, float defaultValue, float minimum, float maximum, string description)
        {
            return Config.Bind(section, key, defaultValue,
                new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum)));
        }

        private void Update()
        {
            if (IsPanelHotkeyPressed())
                panelVisible = !panelVisible;

            UpdateCursorState();

            Time.timeScale = Mathf.Clamp(GameSpeedMultiplier.Value, 0.05f, 20f);

            if (Time.unscaledTime >= nextRefreshTime)
            {
                nextRefreshTime = Time.unscaledTime + 1f;
                ApplyRuntimeSettings();
                MaintainVitals();
            }

            UpdateFlight();
        }

        private void ApplyRuntimeSettings()
        {
            foreach (PlayerMovement movement in Resources.FindObjectsOfTypeAll<PlayerMovement>())
            {
                if (!IsSceneComponent(movement)) continue;
                MovementBaseline baseline;
                if (!movementBaselines.TryGetValue(movement, out baseline))
                {
                    baseline = new MovementBaseline(ReadFloat(WalkSpeedField, movement), ReadFloat(SprintSpeedField, movement), ReadFloat(JumpForceField, movement));
                    movementBaselines[movement] = baseline;
                }
                WriteFloat(WalkSpeedField, movement, baseline.Walk * WalkSpeedMultiplier.Value);
                WriteFloat(SprintSpeedField, movement, baseline.Sprint * SprintSpeedMultiplier.Value);
                WriteFloat(JumpForceField, movement, baseline.Jump * JumpForceMultiplier.Value);
            }

            foreach (FishingRod rod in Resources.FindObjectsOfTypeAll<FishingRod>())
            {
                if (!IsSceneComponent(rod)) continue;
                RodBaseline baseline;
                if (!rodBaselines.TryGetValue(rod, out baseline))
                {
                    baseline = new RodBaseline(ReadFloat(ReelSpeedField, rod), ReadFloat(CastForceField, rod), ReadFloat(MaxLineLengthField, rod));
                    rodBaselines[rod] = baseline;
                }
                WriteFloat(ReelSpeedField, rod, baseline.Reel * ReelSpeedMultiplier.Value);
                WriteFloat(CastForceField, rod, baseline.Cast * CastForceMultiplier.Value);
                WriteFloat(MaxLineLengthField, rod, baseline.Line * MaxLineLengthMultiplier.Value);
            }

            foreach (Boat boat in Resources.FindObjectsOfTypeAll<Boat>())
            {
                if (!IsSceneComponent(boat)) continue;
                BoatBaseline baseline;
                if (!boatBaselines.TryGetValue(boat, out baseline))
                {
                    baseline = new BoatBaseline(ReadFloat(BoatMaxVelocityField, boat));
                    boatBaselines[boat] = baseline;
                }
                WriteFloat(BoatMaxVelocityField, boat, baseline.MaxVelocity * BoatSpeedMultiplier.Value);
            }

            foreach (Weapon weapon in Resources.FindObjectsOfTypeAll<Weapon>())
            {
                if (!IsSceneComponent(weapon)) continue;
                WeaponBaseline baseline;
                if (!weaponBaselines.TryGetValue(weapon, out baseline))
                {
                    baseline = new WeaponBaseline(ReadFloat(WeaponSpreadField, weapon), ReadBool(WeaponFullAutoField, weapon), ReadFloat(WeaponShotDelayField, weapon));
                    weaponBaselines[weapon] = baseline;
                }
                WriteFloat(WeaponSpreadField, weapon, NoSpread.Value ? 0f : baseline.Spread);
                WriteBool(WeaponFullAutoField, weapon, FullAuto.Value || baseline.FullAuto);
                WriteFloat(WeaponShotDelayField, weapon, baseline.ShotDelay / SafeMultiplier(FireRateMultiplier.Value));
            }

            ApplyCreatureHeadScale();
        }

        private void ApplyCreatureHeadScale()
        {
            float scale = Mathf.Clamp(MonsterHeadScale.Value, 0.05f, 3f);
            foreach (Creature creature in Resources.FindObjectsOfTypeAll<Creature>())
            {
                if (!IsSceneComponent(creature)) continue;
                Transform head = FindCreatureHead(creature.transform);
                if (head == null) continue;

                Vector3 baseline;
                if (!creatureHeadBaselines.TryGetValue(head, out baseline))
                {
                    baseline = head.localScale;
                    creatureHeadBaselines[head] = baseline;
                }
                head.localScale = baseline * scale;
            }
        }

        private static Transform FindCreatureHead(Transform root)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            Transform best = null;
            int bestScore = 0;
            for (int index = 0; index < transforms.Length; index++)
            {
                Transform candidate = transforms[index];
                if (candidate == null || candidate == root) continue;
                string normalized = candidate.name.Replace("_", string.Empty).Replace(" ", string.Empty).ToLowerInvariant();
                int score = GetHeadNameScore(normalized);
                if (score <= bestScore) continue;
                best = candidate;
                bestScore = score;
            }
            return best;
        }

        private static int GetHeadNameScore(string name)
        {
            if (name == "head" || name == "headbone" || name == "bhead") return 100;
            if (name.Contains("head") && !name.Contains("ahead")) return 90;
            if (name.Contains("skull") || name.Contains("cranium")) return 85;
            if (name.Contains("face")) return 75;
            if (name.Contains("jaw")) return 65;
            if (name.Contains("mouth")) return 55;
            return 0;
        }

        private IEnumerator RefreshBaitSettings()
        {
            while (true)
            {
                foreach (BaitInfo bait in Resources.FindObjectsOfTypeAll<BaitInfo>())
                {
                    if (bait == null) continue;
                    BaitBaseline baseline;
                    if (!baitBaselines.TryGetValue(bait, out baseline))
                    {
                        baseline = new BaitBaseline((Vector2)BaitCatchTimeField.GetValue(bait), (float)BaitLossChanceField.GetValue(bait));
                        baitBaselines[bait] = baseline;
                    }
                    BaitCatchTimeField.SetValue(bait, InstantCatch.Value ? Vector2.zero : baseline.CatchTime);
                    BaitLossChanceField.SetValue(bait, NoBaitConsumption.Value ? 0f : baseline.LossChance);
                }
                yield return new WaitForSecondsRealtime(2f);
            }
        }

        private void MaintainVitals()
        {
            Player player = Player.LocalPlayer;
            if (player == null || player.Vitals == null) return;
            if (InfiniteHealth.Value)
            {
                int maximum = (int)AccessTools.Field(typeof(PlayerVitals), "_maxHealth").GetValue(player.Vitals);
                if (player.Vitals.Health < maximum) player.Vitals.Heal(maximum - player.Vitals.Health);
            }
            if (KeepFullness.Value)
            {
                int maximum = (int)AccessTools.Field(typeof(PlayerVitals), "_maxFullness").GetValue(player.Vitals);
                if (player.Vitals.Fullness < maximum) player.Vitals.RestoreFullness(maximum - player.Vitals.Fullness);
            }
        }

        private void UpdateFlight()
        {
            Player player = Player.LocalPlayer;
            if (!FlyMode.Value || player == null || player.Rigidbody == null || player.Movement == null)
            {
                StopFlight();
                return;
            }

            Rigidbody body = player.Rigidbody;
            if (flyingRigidbody != body)
            {
                StopFlight();
                flyingRigidbody = body;
                flyingMovement = player.Movement;
                flyingWasKinematic = body.isKinematic;
                flyingUsedGravity = body.useGravity;
                flyingMovementEnabled = player.Movement.enabled;
                body.isKinematic = true;
                body.useGravity = false;
                player.Movement.enabled = false;
            }

            Transform cameraTransform = player.CamObject != null ? player.CamObject : player.Transform;
            Vector3 direction = Vector3.zero;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.wKey.isPressed) direction += cameraTransform.forward;
            if (keyboard.sKey.isPressed) direction -= cameraTransform.forward;
            if (keyboard.dKey.isPressed) direction += cameraTransform.right;
            if (keyboard.aKey.isPressed) direction -= cameraTransform.right;
            if (keyboard.spaceKey.isPressed) direction += Vector3.up;
            if (keyboard.leftCtrlKey.isPressed) direction += Vector3.down;
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            Vector3 newPosition = body.position + direction * FlySpeed.Value * Time.unscaledDeltaTime;
            body.position = newPosition;
            player.Transform.position = newPosition;
        }

        private static bool IsPanelHotkeyPressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;
            Key inputKey;
            if (Enum.TryParse<Key>(PanelHotkey.Value.ToString(), true, out inputKey))
                return keyboard[inputKey].wasPressedThisFrame;
            return keyboard.f10Key.wasPressedThisFrame;
        }

        private void StopFlight()
        {
            if (flyingRigidbody != null)
            {
                flyingRigidbody.isKinematic = flyingWasKinematic;
                flyingRigidbody.useGravity = flyingUsedGravity;
            }
            if (flyingMovement != null) flyingMovement.enabled = flyingMovementEnabled;
            flyingRigidbody = null;
            flyingMovement = null;
        }

        private void UpdateCursorState()
        {
            if (panelVisible && !cursorCaptured)
            {
                previousCursorVisible = Cursor.visible;
                previousCursorLock = Cursor.lockState;
                cursorCaptured = true;
            }
            if (panelVisible)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else if (cursorCaptured)
            {
                Cursor.visible = previousCursorVisible;
                Cursor.lockState = previousCursorLock;
                cursorCaptured = false;
            }
        }

        private void RestoreCursor()
        {
            if (!cursorCaptured) return;
            Cursor.visible = previousCursorVisible;
            Cursor.lockState = previousCursorLock;
            cursorCaptured = false;
        }

        internal static float SafeMultiplier(float value) { return Mathf.Max(0.01f, value); }
        private static bool IsSceneComponent(Component component)
        {
            return component != null && component.gameObject != null && component.gameObject.scene.IsValid();
        }
        private static float ReadFloat(FieldInfo field, object instance) { return field == null ? 0f : (float)field.GetValue(instance); }
        private static bool ReadBool(FieldInfo field, object instance) { return field != null && (bool)field.GetValue(instance); }
        private static void WriteFloat(FieldInfo field, object instance, float value) { if (field != null) field.SetValue(instance, value); }
        private static void WriteBool(FieldInfo field, object instance, bool value) { if (field != null) field.SetValue(instance, value); }

        private void OnDestroy()
        {
            StopFlight();
            RestoreCursor();
            foreach (KeyValuePair<Transform, Vector3> pair in creatureHeadBaselines)
                if (pair.Key != null) pair.Key.localScale = pair.Value;
            creatureHeadBaselines.Clear();
            Time.timeScale = originalTimeScale;
            if (harmony != null) harmony.UnpatchSelf();
            Instance = null;
        }

        private sealed class MovementBaseline
        {
            internal readonly float Walk, Sprint, Jump;
            internal MovementBaseline(float walk, float sprint, float jump) { Walk = walk; Sprint = sprint; Jump = jump; }
        }
        private sealed class RodBaseline
        {
            internal readonly float Reel, Cast, Line;
            internal RodBaseline(float reel, float cast, float line) { Reel = reel; Cast = cast; Line = line; }
        }
        private sealed class BoatBaseline
        {
            internal readonly float MaxVelocity;
            internal BoatBaseline(float value) { MaxVelocity = value; }
        }
        private sealed class WeaponBaseline
        {
            internal readonly float Spread, ShotDelay;
            internal readonly bool FullAuto;
            internal WeaponBaseline(float spread, bool fullAuto, float shotDelay) { Spread = spread; FullAuto = fullAuto; ShotDelay = shotDelay; }
        }
        private sealed class BaitBaseline
        {
            internal readonly Vector2 CatchTime;
            internal readonly float LossChance;
            internal BaitBaseline(Vector2 catchTime, float lossChance) { CatchTime = catchTime; LossChance = lossChance; }
        }
    }
}
