// <copyright file="ClassArenaChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which registers the player for the class arena (/arenaclasse) while it's announced.
/// </summary>
[Guid("4B9E1D6A-8F25-4C73-B2A8-6D3E9F1C7B24")]
[PlugIn]
[Display(Name = nameof(PlugInResources.ClassArenaChatCommandPlugIn_Name), Description = nameof(PlugInResources.ClassArenaChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(ClassArenaCommand, CharacterStatus.Normal)]
public class ClassArenaChatCommandPlugIn : ArenaChatCommandPlugIn
{
    /// <inheritdoc />
    public override string Key => ClassArenaCommand;
}
