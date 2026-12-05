// <copyright file="SkillListViewPlugInSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Character;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The implementation of the <see cref="ISkillListViewPlugIn"/> for season 2 clients.
/// The skill entries are like the ones of version 0.95, but there is a list type after the count.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.SkillListViewPlugInSeason2_Name), Description = nameof(PlugInResources.SkillListViewPlugInSeason2_Description), ResourceType = typeof(PlugInResources))]
[Guid("E4A7B2C9-5D1F-4A36-9B8E-0C3F6D2A7E51")]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class SkillListViewPlugInSeason2 : SkillListViewPlugIn075
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SkillListViewPlugInSeason2"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public SkillListViewPlugInSeason2(RemotePlayer player)
        : base(player)
    {
    }

    /// <inheritdoc/>
    public override async ValueTask AddSkillAsync(Skill skill)
    {
        var skillIndex = this.AddSkillToList(skill);
        await this.Player.Connection.SendSkillAddedSeason2Async(0, skillIndex, this.GetSkillNumberAndLevel(skill)).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override async ValueTask RemoveSkillAsync(Skill skill)
    {
        var skillIndex = (byte)this.SkillList.IndexOf(skill);
        await this.Player.Connection.SendSkillRemovedSeason2Async(0, skillIndex, this.GetSkillNumberAndLevel(skill)).ConfigureAwait(false);
        this.SkillList[skillIndex] = null;
    }

    /// <inheritdoc/>
    public override async ValueTask UpdateSkillListAsync()
    {
        var connection = this.Player.Connection;
        if (connection is null)
        {
            return;
        }

        this.BuildSkillList();

        int Write()
        {
            var size = SkillListUpdateSeason2Ref.GetRequiredSize(this.SkillList.Count);
            var span = connection.Output.GetSpan(size)[..size];
            var packet = new SkillListUpdateSeason2Ref(span)
            {
                Count = (byte)this.SkillList.Count,
            };

            for (byte i = 0; i < this.SkillList.Count; i++)
            {
                var skillEntry = packet[i];
                skillEntry.SkillIndex = i;
                skillEntry.SkillNumberAndLevel = this.GetSkillNumberAndLevel(this.SkillList[i]);
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
