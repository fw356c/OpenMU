// <copyright file="OpenNpcWindowPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.NPC;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="IOpenNpcWindowPlugIn"/> for season 2 clients.
/// </summary>
/// <remarks>
/// These clients don't know the NPC dialog of later seasons (C3 F9 12), which offers the buff of NPCs like the
/// Elf Soldier through a button. Back then, talking to the NPC was enough to get the buff. So the buff is requested
/// directly, and the dialog, which the client never showed, is closed again, so that the player can interact
/// with other NPCs. All other windows are opened like for the other clients.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.OpenNpcWindowPlugInSeason2_Name), Description = nameof(PlugInResources.OpenNpcWindowPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("9B4D2E71-3F8A-4C65-A1D7-5E2B8C0F4A93")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class OpenNpcWindowPlugInSeason2 : IOpenNpcWindowPlugIn
{
    private readonly RemotePlayer _player;
    private readonly OpenNpcWindowPlugIn _defaultPlugIn;
    private readonly NpcBuffRequestAction _buffRequestAction = new();
    private readonly CloseNpcDialogAction _closeNpcDialogAction = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="OpenNpcWindowPlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public OpenNpcWindowPlugInSeason2(RemotePlayer player)
    {
        this._player = player;
        this._defaultPlugIn = new OpenNpcWindowPlugIn(player);
    }

    /// <inheritdoc/>
    public async ValueTask OpenNpcWindowAsync(NpcWindow window)
    {
        if (window != NpcWindow.NpcDialog)
        {
            await this._defaultPlugIn.OpenNpcWindowAsync(window).ConfigureAwait(false);
            return;
        }

        await this._buffRequestAction.RequestBuffAsync(this._player).ConfigureAwait(false);
        await this._closeNpcDialogAction.CloseNpcDialogAsync(this._player).ConfigureAwait(false);
    }
}
