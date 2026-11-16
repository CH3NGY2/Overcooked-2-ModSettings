using System.Collections.Generic;
using UnityEngine;

namespace OC2ModSettings
{
    internal sealed partial class NativePage
    {
        private sealed class PlayerLease { internal PlayerControls Player; internal Suppressor Token; }
        private readonly List<PlayerLease> players = new List<PlayerLease>();
        private void AcquireGameplayInput()
        {
            if (!(root is InGameRootMenu)) return;
            foreach (PlayerControls player in UnityEngine.Object.FindObjectsOfType<PlayerControls>())
                players.Add(new PlayerLease { Player = player, Token = player.Suppress(this) });
        }
        private void ReleaseGameplayInput()
        {
            foreach (PlayerLease lease in players)
                if (lease.Player != null) lease.Player.ReleaseSuppressor(lease.Token);
                else lease.Token.Release();
            players.Clear();
        }
    }
}
