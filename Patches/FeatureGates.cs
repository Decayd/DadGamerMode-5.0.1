using System;
using BepInEx.Configuration;
using RDPrint.DadGamerMode.Features;

namespace RDPrint.DadGamerMode.Patches
{
    /// <summary>
    /// When each group of patches is needed. Each gate must be true whenever any of its patches
    /// would change game behaviour; it is fine for a gate to be true more often than that.
    /// </summary>
    internal static class FeatureGates
    {
        private static bool On(ConfigEntry<bool> entry) => entry != null && entry.Value;

        private static bool NotDefault(ConfigEntry<int> entry, int normal) => entry != null && entry.Value != normal;

        /// <summary>Damage scaling, Godmode, Keep 1 Health, Health Pool, Second Chance, enemy damage.</summary>
        internal static bool HealthCore()
        {
            return On(dadGamerPlugin.Godmode)
                || On(dadGamerPlugin.Keep1Health)
                || On(dadGamerPlugin.IgnoreHeadShotDamage)
                || On(dadGamerPlugin.PercentageHeadShotDamageOnly)
                || NotDefault(dadGamerPlugin.CustomDamageModeVal, 100)
                || On(dadGamerPlugin.HealthPoolMode)
                || On(dadGamerPlugin.SecondChanceMode)
                || (dadGamerPlugin.enemyDamageMultiplier != null && Math.Abs(dadGamerPlugin.enemyDamageMultiplier.Value - 1f) > 0.0001f);
        }

        /// <summary>COD Mode blocks pain, fractures and bleeds unless Keep Bleeds &amp; Fractures is on.</summary>
        internal static bool CodDebuffBlock()
        {
            return On(dadGamerPlugin.CODModeToggle) && !On(dadGamerPlugin.CODBleedingDamageToggle);
        }

        internal static bool HealthPool() => On(dadGamerPlugin.HealthPoolMode);

        internal static bool EquipmentDurability() => On(dadGamerPlugin.NoEquipmentDurabilityLoss);

        internal static bool MedSpeed() => On(dadGamerPlugin.FasterMedSurgery) || On(dadGamerPlugin.FasterEatingDrinking);

        internal static bool InfiniteMedical() => On(dadGamerPlugin.InfiniteMedicalUses);

        internal static bool StaminaRegen() => StaminaRegenHelpers.GetRegenMultiplier() > 1f;

        internal static bool ItemWeight() => NotDefault(dadGamerPlugin.totalWeightReductionPercentage, 100);

        internal static bool StormtrooperAim() => On(dadGamerPlugin.StormtrooperAimEnabled);

        internal static bool IgnoreEnemyArmor() => On(dadGamerPlugin.IgnoreEnemyArmor);

        internal static bool NoWeaponJams() => On(dadGamerPlugin.NoWeaponJams);

        internal static bool RecoilReduction() => dadGamerPlugin.WeaponRecoilReduction != null && dadGamerPlugin.WeaponRecoilReduction.Value > 0;

        internal static bool WeaponDurability() => On(dadGamerPlugin.NoWeaponDurabilityLoss);

        internal static bool InfiniteAmmo() => On(dadGamerPlugin.InfiniteAmmo);

        /// <summary>The single-shot patch also remembers each magazine's ammo type for Auto Reload.</summary>
        internal static bool InfiniteAmmoOrAutoReload() => On(dadGamerPlugin.InfiniteAmmo) || On(dadGamerPlugin.AutoReloadMagazines);

        internal static bool NoConcussion() => On(dadGamerPlugin.NoConcussionBlurTunnelVision);

        internal static bool NoArmorPenalties() => On(dadGamerPlugin.NoArmorPenalties);

        internal static bool NoFoliageSlowdown() => On(dadGamerPlugin.NoFoliageSlowdown);

        internal static bool FasterLootSearch() => On(dadGamerPlugin.FasterLootSearch);

        internal static bool FasterInteraction() => On(dadGamerPlugin.FasterInteractionSpeed);

        internal static bool AnyExtraction() => On(dadGamerPlugin.UseAnyExtractionPoint);

        internal static bool UnlockAnyDoor() => On(dadGamerPlugin.UnlockAnyDoor);

        internal static bool StoreAnyItem() => On(dadGamerPlugin.StoreAnyItemInAnyContainer);

        internal static bool SkillXp() => PlayerSkillHelpers.GetSkillXpMultiplier() > 1.0001f;

        internal static bool MovementSpeed() => On(dadGamerPlugin.PlayerMovementSpeedEnabled) || On(dadGamerPlugin.OddJobMode);

        internal static bool OddJob() => On(dadGamerPlugin.OddJobMode);

        internal static bool MoonJump() => On(dadGamerPlugin.MoonJumpEnabled);

        internal static bool TurboFireRate() => On(dadGamerPlugin.TurboFireRateEnabled) && NotDefault(dadGamerPlugin.TurboFireRateBonusPercent, 0);

        internal static bool LaunchMode() => On(dadGamerPlugin.LaunchModeEnabled);

        internal static bool Paintball() => On(dadGamerPlugin.PaintballMode);

        internal static bool ConfettiHeadshots() => On(dadGamerPlugin.ConfettiHeadshots);

        /// <summary>Stays true after the first pitched voice line so pooled sources get their pitch reset.</summary>
        internal static bool SqueakyVoices() => On(dadGamerPlugin.KickedInTheNutsMode) || SqueakyVoiceSpeechPatch.PitchApplied;

        internal static bool InstantProduction() => On(dadGamerPlugin.InstantProductionEnabled);

        /// <summary>Kept while paused so turning Pause off mid-pause cannot leave the game half frozen.</summary>
        internal static bool Pause() => On(dadGamerPlugin.PauseEnabled) || On(dadGamerPlugin.AutoPauseOnFocusLoss) || PauseComponent.IsPaused;
    }
}
