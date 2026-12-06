// <copyright file="UpdateStatsPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Character;

using System.Collections.Frozen;
using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="IUpdateStatsPlugIn"/> for season 2 clients, which get the health, shield,
/// mana and ability as 32-bit values.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.UpdateStatsPlugInSeason2_Name), Description = nameof(PlugInResources.UpdateStatsPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("3C7E9A15-8B2D-4F46-A0C3-6E1D9B4F2A78")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class UpdateStatsPlugInSeason2 : UpdateStatsBasePlugIn
{
    private static readonly FrozenDictionary<AttributeDefinition, Func<RemotePlayer, ValueTask>> AttributeChangeActions = new Dictionary<AttributeDefinition, Func<RemotePlayer, ValueTask>>
    {
        { Stats.CurrentHealth, OnCurrentHealthOrShieldChangedAsync },
        { Stats.CurrentShield, OnCurrentHealthOrShieldChangedAsync },
        { Stats.MaximumHealth, OnMaximumHealthOrShieldChangedAsync },
        { Stats.MaximumShield, OnMaximumHealthOrShieldChangedAsync },
        { Stats.CurrentMana, OnCurrentManaOrAbilityChangedAsync },
        { Stats.CurrentAbility, OnCurrentManaOrAbilityChangedAsync },
        { Stats.MaximumMana, OnMaximumManaOrAbilityChangedAsync },
        { Stats.MaximumAbility, OnMaximumManaOrAbilityChangedAsync },
    }.ToFrozenDictionary();

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateStatsPlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public UpdateStatsPlugInSeason2(RemotePlayer player)
        : base(player, AttributeChangeActions)
    {
    }

    private static async ValueTask OnMaximumHealthOrShieldChangedAsync(RemotePlayer player)
    {
        await player.Connection.SendMaximumHealthAndShieldSeason2Async(
            (uint)Math.Max(0, player.Attributes![Stats.MaximumHealth]),
            (uint)Math.Max(0, player.Attributes[Stats.MaximumShield])).ConfigureAwait(false);
    }

    private static async ValueTask OnMaximumManaOrAbilityChangedAsync(RemotePlayer player)
    {
        await player.Connection.SendMaximumManaAndAbilitySeason2Async(
            (uint)Math.Max(0, player.Attributes![Stats.MaximumMana]),
            (uint)Math.Max(0, player.Attributes[Stats.MaximumAbility])).ConfigureAwait(false);
    }

    private static async ValueTask OnCurrentHealthOrShieldChangedAsync(RemotePlayer player)
    {
        await player.Connection.SendCurrentHealthAndShieldSeason2Async(
            (uint)Math.Max(0, player.Attributes![Stats.CurrentHealth]),
            (uint)Math.Max(0, player.Attributes[Stats.CurrentShield])).ConfigureAwait(false);
    }

    private static async ValueTask OnCurrentManaOrAbilityChangedAsync(RemotePlayer player)
    {
        await player.Connection.SendCurrentManaAndAbilitySeason2Async(
            (uint)Math.Max(0, player.Attributes![Stats.CurrentMana]),
            (uint)Math.Max(0, player.Attributes[Stats.CurrentAbility])).ConfigureAwait(false);
    }
}
