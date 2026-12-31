using System;
using Comfort.Common;
using EFT;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    /// <summary>
    /// Native pointers of the local player and the objects patches most often compare against.
    ///
    /// Working out "is this the local player?" the old way (Singleton&lt;GameWorld&gt;.Instance, then
    /// MainPlayer, then a child object) makes several IL2CPP calls and allocates a new interop wrapper
    /// for each step. Several patches did that for every bot on every call. Comparing the native
    /// pointer of the object a patch already has against a cached pointer costs nothing.
    ///
    /// The cache is re-read from the game about once a second and cleared at the start of every raid,
    /// so it never holds a pointer from an earlier raid for long. Until it has a value, callers fall
    /// back to their original check, so behaviour is the same as before, only cheaper.
    /// </summary>
    internal static class LocalPlayerCache
    {
        private const int RevalidateEveryFrames = 60;

        private static int _resolvedFrame = int.MinValue;
        private static IntPtr _player;
        private static IntPtr _healthController;
        private static IntPtr _movementContext;
        private static IntPtr _physical;
        private static IntPtr _inventoryController;
        private static IntPtr _proceduralWeaponAnimation;

        internal static void Reset()
        {
            _resolvedFrame = int.MinValue;
            ClearPointers();
        }

        internal static bool TryGetPlayer(out IntPtr pointer) => TryGet(ref _player, out pointer);

        internal static bool TryGetHealthController(out IntPtr pointer) => TryGet(ref _healthController, out pointer);

        internal static bool TryGetMovementContext(out IntPtr pointer) => TryGet(ref _movementContext, out pointer);

        internal static bool TryGetPhysical(out IntPtr pointer) => TryGet(ref _physical, out pointer);

        internal static bool TryGetInventoryController(out IntPtr pointer) => TryGet(ref _inventoryController, out pointer);

        internal static bool TryGetProceduralWeaponAnimation(out IntPtr pointer) => TryGet(ref _proceduralWeaponAnimation, out pointer);

        /// <summary>True when <paramref name="player"/> is the local player.</summary>
        internal static bool IsLocalPlayer(Player player)
        {
            if (player == null)
            {
                return false;
            }

            if (TryGetPlayer(out IntPtr local))
            {
                return player.Pointer == local;
            }

            return player.IsYourPlayer;
        }

        private static bool TryGet(ref IntPtr field, out IntPtr pointer)
        {
            EnsureFresh();
            pointer = field;
            return pointer != IntPtr.Zero;
        }

        private static void EnsureFresh()
        {
            int frame = Time.frameCount;
            if (_player != IntPtr.Zero && frame - _resolvedFrame < RevalidateEveryFrames && frame >= _resolvedFrame)
            {
                return;
            }

            if (frame == _resolvedFrame)
            {
                // Already tried this frame and found no local player yet.
                return;
            }

            _resolvedFrame = frame;
            Resolve();
        }

        private static void Resolve()
        {
            try
            {
                Player player = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance?.MainPlayer : null;
                if (player == null)
                {
                    ClearPointers();
                    return;
                }

                _player = player.Pointer;
                _healthController = PointerOf(player.ActiveHealthController);
                _movementContext = PointerOf(player.MovementContext);
                _physical = PointerOf(player.Physical);
                _inventoryController = PointerOf(player.InventoryController);
                _proceduralWeaponAnimation = PointerOf(player.ProceduralWeaponAnimation);
            }
            catch (Exception e)
            {
                ClearPointers();
                dadGamerPlugin.Logger?.LogDebug($"DadGamerMode: local player lookup failed, using the slow check: {e.Message}");
            }
        }

        private static IntPtr PointerOf(Il2CppObjectBase obj)
        {
            return obj == null ? IntPtr.Zero : obj.Pointer;
        }

        private static void ClearPointers()
        {
            _player = IntPtr.Zero;
            _healthController = IntPtr.Zero;
            _movementContext = IntPtr.Zero;
            _physical = IntPtr.Zero;
            _inventoryController = IntPtr.Zero;
            _proceduralWeaponAnimation = IntPtr.Zero;
        }
    }
}
