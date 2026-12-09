// <copyright file="ItemRainGameServerState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// The state of the item rain on a game server.
/// </summary>
public class ItemRainGameServerState : PeriodicTaskGameServerState
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ItemRainGameServerState"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    public ItemRainGameServerState(IGameContext context)
        : base(context)
    {
    }

    /// <summary>
    /// Gets the lots which already dropped in the running rain.
    /// </summary>
    public HashSet<ItemRainLot> DroppedLots { get; } = new();

    /// <inheritdoc />
    public override string Description => "Item rain";
}
