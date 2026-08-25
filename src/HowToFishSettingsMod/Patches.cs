using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HowToFishSettingsMod
{
    [HarmonyPatch(typeof(Weapon), "get_Damage")]
    internal static class WeaponDamagePatch
    {
        private static void Postfix(ref int __result)
        {
            __result = Mathf.Max(0, Mathf.RoundToInt(__result * Plugin.WeaponDamageMultiplier.Value));
        }
    }

    [HarmonyPatch(typeof(Weapon), "get_Ammo")]
    internal static class WeaponAmmoGetterPatch
    {
        private static void Postfix(Weapon __instance, ref int __result)
        {
            if (!Plugin.InfiniteAmmo.Value || __instance.Attachments == null) return;
            __result = Mathf.Max(1, __instance.Attachments.AmmoPerMag);
        }
    }

    [HarmonyPatch(typeof(Weapon), "Shoot")]
    internal static class WeaponShootPatch
    {
        private static void Postfix(Weapon __instance)
        {
            if (!Plugin.InfiniteAmmo.Value) return;
            FieldInfo ammoField = AccessTools.Field(typeof(Weapon), "<Ammo>k__BackingField");
            int amount = __instance.Attachments == null ? 1 : Mathf.Max(1, __instance.Attachments.AmmoPerMag);
            ammoField.SetValue(__instance, amount);
        }
    }

    [HarmonyPatch(typeof(Weapon), "Reload")]
    internal static class WeaponReloadPatch
    {
        private static bool Prefix() { return !Plugin.InfiniteAmmo.Value; }
    }

    [HarmonyPatch(typeof(Weapon), "AddModelRecoil")]
    internal static class WeaponModelRecoilPatch
    {
        private static bool Prefix() { return !Plugin.NoRecoil.Value; }
    }

    [HarmonyPatch(typeof(PlayerCamera), "Recoil")]
    internal static class CameraRecoilPatch
    {
        private static bool Prefix() { return !Plugin.NoRecoil.Value; }
    }

    [HarmonyPatch(typeof(PlayerToolMovement), "Recoil")]
    internal static class ToolRecoilPatch
    {
        private static bool Prefix() { return !Plugin.NoRecoil.Value; }
    }

    [HarmonyPatch(typeof(PlayerVitals), "TakeDamage")]
    internal static class PlayerDamagePatch
    {
        private static bool Prefix(ref int amount)
        {
            if (Plugin.InfiniteHealth.Value) return false;
            if (amount > 0)
                amount = Mathf.Max(1, Mathf.CeilToInt(amount / Plugin.SafeMultiplier(Plugin.DefenseMultiplier.Value)));
            return true;
        }
    }

    [HarmonyPatch(typeof(PlayerVitals), "LowerFullness")]
    internal static class FullnessPatch
    {
        private static bool Prefix() { return !Plugin.KeepFullness.Value; }
    }

    [HarmonyPatch(typeof(PlayerVitals), "LocalHit")]
    internal static class NpcDamagePatch
    {
        private static bool Prefix(bool fromNpc) { return !(Plugin.NoFishAttack.Value && fromNpc); }
    }

    [HarmonyPatch(typeof(Bait), "get_RandomizedCatchTime")]
    internal static class InstantCatchPatch
    {
        private static void Postfix(ref float __result)
        {
            if (Plugin.InstantCatch.Value) __result = 0f;
        }
    }

    [HarmonyPatch(typeof(Bait), "IncreaseAboveWaterTime")]
    internal static class FishEscapePatch
    {
        private static bool Prefix(Bait __instance)
        {
            if (!Plugin.FishNeverEscapes.Value) return true;
            return __instance.ItemOnBait == null && __instance.ServerItemOnBait == null;
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), "ServerOnBaitUsed")]
    internal static class BaitConsumptionPatch
    {
        private static bool Prefix() { return !Plugin.NoBaitConsumption.Value; }
    }

    [HarmonyPatch(typeof(CreatureManager), "HookItem")]
    internal static class DripCatchPatch
    {
        private static void Postfix(Bait bait)
        {
            if (!Plugin.AlwaysDripFish.Value || bait == null) return;
            Item item = bait.ServerItemOnBait != null ? bait.ServerItemOnBait : bait.ItemOnBait;
            if (item != null && item.Creature != null && item.Creature.BossType == BossType.None)
                item.Creature.SetDrip();
        }
    }

    [HarmonyPatch(typeof(Item), "get_RandomizedWeight")]
    internal static class CreatureWeightPatch
    {
        private static void Postfix(Item __instance, ref float __result)
        {
            if (__instance.Creature != null)
                __result *= Plugin.FishWeightMultiplier.Value;
        }
    }

    [HarmonyPatch(typeof(SaveManager), "ItemToSavedItem")]
    internal static class SaveCreatureWeightPatch
    {
        private static void Postfix(Item item, SavedItem __result)
        {
            float multiplier = Plugin.FishWeightMultiplier.Value;
            if (item != null && item.Creature != null && __result != null && Math.Abs(multiplier) > 0.0001f)
                __result.Weight /= multiplier;
        }
    }

    [HarmonyPatch(typeof(CasinoManager), "ServerRouletteResult")]
    internal static class RouletteWinPatch
    {
        private static void Prefix(ref BetColor winColor)
        {
            if (!Plugin.AlwaysWinRoulette.Value) return;
            FieldInfo chosenField = AccessTools.Field(typeof(CasinoManager), "_curBetColor");
            winColor = (BetColor)chosenField.GetValue(null);
        }
    }

    [HarmonyPatch(typeof(SkinPreset), "GetRandomSkinIndex")]
    internal static class BestSlotPrizePatch
    {
        private static void Prefix(ref Rarity rarity)
        {
            if (Plugin.AlwaysBestSlotPrize.Value && Plugin.SlotRollInProgress) rarity = (Rarity)3;
        }
    }

    [HarmonyPatch(typeof(SlotMachineManager), "RollRandom")]
    internal static class SlotRollScopePatch
    {
        private static void Prefix() { Plugin.SlotRollInProgress = true; }
        private static Exception Finalizer(Exception __exception)
        {
            Plugin.SlotRollInProgress = false;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(BossManager), "TickUpdate")]
    internal static class UnlimitedBossTimePatch
    {
        private static bool Prefix() { return !Plugin.UnlimitedBossTime.Value; }
    }

    [HarmonyPatch(typeof(AttackingFish), "AttackTarget")]
    internal static class AttackingFishPatch
    {
        private static bool Prefix() { return !Plugin.NoFishAttack.Value; }
    }

    [HarmonyPatch(typeof(Pufferfish), "FollowPlayer")]
    internal static class PufferfishAttackPatch
    {
        private static bool Prefix() { return !Plugin.NoFishAttack.Value; }
    }

    [HarmonyPatch(typeof(CrabArms), "AttackTarget")]
    internal static class CrabAttackPatch
    {
        private static bool Prefix() { return !Plugin.NoFishAttack.Value; }
    }
}
