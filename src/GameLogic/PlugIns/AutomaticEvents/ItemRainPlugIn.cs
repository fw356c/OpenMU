// <copyright file="ItemRainPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The item rain: announced some minutes before, lots of items drop around a place, each some seconds after the start,
/// and every player can pick them up.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ItemRainPlugIn_Name), Description = nameof(PlugInResources.ItemRainPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("3F9B1E7C-2D84-4A56-B1C9-8E4D6A2F5B73")]
public class ItemRainPlugIn : PeriodicTaskBasePlugIn<ItemRainConfiguration, ItemRainGameServerState>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    /// <inheritdoc />
    public object CreateDefaultConfig() => ItemRainConfiguration.CreateDefault();

    /// <inheritdoc />
    public override async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        await base.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
        var state = this.GetStateByGameContext(gameContext);
        if (state.State != PeriodicTaskState.Started || this.Configuration is not { } configuration)
        {
            return;
        }

        var elapsed = DateTime.UtcNow - state.LastRunUtc;
        var dueLots = configuration.Lots.Where(l => !state.DroppedLots.Contains(l) && elapsed.TotalSeconds >= l.DelaySeconds).ToList();
        if (dueLots.Count == 0 || await gameContext.GetMapAsync((ushort)configuration.MapNumber).ConfigureAwait(false) is not { } map)
        {
            return;
        }

        foreach (var lot in dueLots)
        {
            state.DroppedLots.Add(lot);
            if (gameContext.Configuration.Items.FirstOrDefault(i => i.Group == lot.ItemGroup && i.Number == lot.ItemNumber && i.IsActive) is not { } definition)
            {
                continue;
            }

            for (var i = 0; i < Math.Max((int)lot.Count, 1); i++)
            {
                var item = new TemporaryItem
                {
                    Definition = definition,
                    Level = Math.Min(lot.Level, definition.MaximumItemLevel),
                    Durability = definition.Durability > 0 && definition.MaximumItemLevel == 0 ? 1 : definition.Durability,
                };
                var position = map.Terrain.GetRandomCoordinate(new Point(configuration.X, configuration.Y), configuration.Range);
                await map.AddAsync(new DroppedItem(item, position, map, null, null)).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    protected override ItemRainGameServerState CreateState(IGameContext gameContext) => new(gameContext);

    /// <inheritdoc />
    protected override ValueTask OnPrepareEventAsync(ItemRainGameServerState state) => ValueTask.CompletedTask;

    /// <inheritdoc />
    protected override async ValueTask OnPreparedAsync(ItemRainGameServerState state)
    {
        var minutes = (int)Math.Ceiling((this.Configuration?.PreStartMessageDelay ?? TimeSpan.Zero).TotalMinutes);
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.ItemRainStartsSoon), minutes).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnStartedAsync(ItemRainGameServerState state)
    {
        state.DroppedLots.Clear();
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.ItemRainStarted)).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFinishedAsync(ItemRainGameServerState state)
    {
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.ItemRainEnded)).ConfigureAwait(false);
    }
}
