using System;
using System.Collections.Generic;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    /// <summary>
    /// Applies each Harmony patch only while a setting that needs it is on.
    ///
    /// On SPT 5.0 every patched game method runs through an IL2CPP-to-managed trampoline that
    /// marshals its arguments into new interop wrapper objects on every call, before the prefix
    /// even gets to check a setting. Many of the methods this mod patches run for every player and
    /// bot every frame (movement, health ticks, bot aiming, fire operations, audio release), so
    /// leaving all of them patched cost frame time and GC pressure even with every feature off.
    ///
    /// Each patch keeps its own setting checks, so a patch that is on when it does not strictly
    /// need to be is only a little slower, never wrong. This manager therefore fails open: if a
    /// gate throws, or Harmony cannot remove a patch, the patch simply stays applied.
    /// </summary>
    internal static class FeaturePatchManager
    {
        private sealed class Entry
        {
            internal Entry(ModulePatch patch, Func<bool> wanted)
            {
                Patch = patch;
                Wanted = wanted;
            }

            internal readonly ModulePatch Patch;
            internal readonly Func<bool> Wanted;
            internal bool Active;
            internal bool Broken;
            internal bool Stuck;

            internal string Name => Patch.GetType().Name;
        }

        private static readonly List<Entry> Entries = new List<Entry>();
        private static bool _reconciling;
        private static bool _reconcileQueued;

        /// <summary>Patches that must always be applied (raid setup, rare UI or hideout hooks).</summary>
        internal static void Always(params ModulePatch[] patches)
        {
            for (int i = 0; i < patches.Length; i++)
            {
                Add(patches[i], null);
            }
        }

        /// <summary>Patches that are only applied while <paramref name="wanted"/> returns true.</summary>
        internal static void When(Func<bool> wanted, params ModulePatch[] patches)
        {
            for (int i = 0; i < patches.Length; i++)
            {
                Add(patches[i], wanted);
            }
        }

        private static void Add(ModulePatch patch, Func<bool> wanted)
        {
            if (patch == null)
            {
                return;
            }

            Entry entry = new Entry(patch, wanted);
            Entries.Add(entry);

            if (wanted == null || IsWanted(entry))
            {
                TryEnable(entry);
            }
        }

        /// <summary>
        /// Brings every gated patch in line with the current settings. Cheap when nothing changed
        /// (one predicate per patch), so it is safe to call on every setting change.
        /// </summary>
        internal static void Reconcile()
        {
            if (_reconciling)
            {
                // A setting changed while patches were being applied; run once more afterwards.
                _reconcileQueued = true;
                return;
            }

            _reconciling = true;
            try
            {
                do
                {
                    _reconcileQueued = false;
                    for (int i = 0; i < Entries.Count; i++)
                    {
                        Entry entry = Entries[i];
                        if (entry.Wanted == null || entry.Broken)
                        {
                            continue;
                        }

                        bool wanted = IsWanted(entry);
                        if (wanted && !entry.Active)
                        {
                            TryEnable(entry);
                        }
                        else if (!wanted && entry.Active && !entry.Stuck)
                        {
                            TryDisable(entry);
                        }
                    }
                }
                while (_reconcileQueued);
            }
            finally
            {
                _reconciling = false;
            }
        }

        internal static void LogSummary()
        {
            int active = 0;
            int broken = 0;
            for (int i = 0; i < Entries.Count; i++)
            {
                if (Entries[i].Active)
                {
                    active++;
                }

                if (Entries[i].Broken)
                {
                    broken++;
                }
            }

            dadGamerPlugin.Logger?.LogInfo(
                $"DadGamerMode: {active} of {Entries.Count} patches applied for the current settings; the rest apply when their setting is turned on"
                + (broken > 0 ? $" ({broken} could not be applied, see errors above)" : string.Empty));
        }

        private static bool IsWanted(Entry entry)
        {
            try
            {
                return entry.Wanted();
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogWarning($"DadGamerMode: could not evaluate the setting gate for {entry.Name}, keeping it applied: {e.Message}");
                return true;
            }
        }

        private static void TryEnable(Entry entry)
        {
            try
            {
                entry.Patch.Enable();
                entry.Active = true;
            }
            catch (Exception e)
            {
                // A missing or renamed target must not stop the rest of the mod from loading.
                entry.Broken = true;
                entry.Active = false;
                dadGamerPlugin.Logger?.LogError($"DadGamerMode: {entry.Name} could not be applied and is skipped: {e.Message}");
            }
        }

        private static void TryDisable(Entry entry)
        {
            try
            {
                entry.Patch.Disable();
                entry.Active = false;
            }
            catch (Exception e)
            {
                // Leave it applied; its prefix still checks the setting itself.
                entry.Stuck = true;
                dadGamerPlugin.Logger?.LogWarning($"DadGamerMode: {entry.Name} could not be removed and stays applied: {e.Message}");
            }
        }
    }
}
