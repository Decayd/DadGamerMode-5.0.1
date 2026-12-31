using System;
using BepInEx.Logging;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class MaxStaminaComponent : MonoBehaviour
    {
        public MaxStaminaComponent(IntPtr pointer) : base(pointer)
        {
        }

        private GameWorld _gameWorld;
        private Player player;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private void Start()
        {
            ResolvePlayer();
        }

        private bool ResolvePlayer()
        {
            if (player != null)
            {
                return true;
            }

            if (_gameWorld == null)
            {
                _gameWorld = GetComponent<GameWorld>() ?? Singleton<GameWorld>.Instance;
            }

            if (_gameWorld != null)
            {
                player = _gameWorld.MainPlayer;
            }

            return player != null;
        }

        private void Update()
        {
            // Check the setting first: with it off this costs nothing per frame
            if (!dadGamerPlugin.MaxStaminaToggle.Value || PauseComponent.IsPaused || !ResolvePlayer())
            {
                return;
            }

            // Read each IL2CPP object once per frame instead of once per use (each read allocates a wrapper)
            Physical physical = player.Physical;
            if (physical == null)
            {
                return;
            }

            var stamina = physical.Stamina;
            var handsStamina = physical.HandsStamina;
            var oxygen = physical.Oxygen;
            stamina.Current = stamina.TotalCapacity.Value;
            handsStamina.Current = handsStamina.TotalCapacity.Value;
            oxygen.Current = oxygen.TotalCapacity.Value;
        }

        public static void Enable(GameWorld gameWorld)
        {
            if (dadGamerPlugin.IsRaid(gameWorld) && gameWorld.gameObject.GetComponent<MaxStaminaComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<MaxStaminaComponent>();
                Logger?.LogDebug("DadGamerMode: Setting Max Stamina");
            }
        }
    }
}