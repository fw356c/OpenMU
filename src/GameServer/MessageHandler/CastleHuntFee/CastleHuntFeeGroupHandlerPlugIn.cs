// <copyright file="CastleHuntFeeGroupHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.CastleHuntFee;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The group handler of the packets of the entry fee of the Land of Trials and the castle chest, a custom extension
/// of the open source client.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CastleHuntFeeGroupHandlerPlugIn_Name), Description = nameof(PlugInResources.CastleHuntFeeGroupHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("E81A5C3F-4D27-4B96-A2C8-7F0E3B5D9A61")]
internal class CastleHuntFeeGroupHandlerPlugIn : GroupPacketHandlerPlugIn
{
    /// <summary>
    /// The group key.
    /// </summary>
    internal const byte GroupKey = 0xF4;

    /// <summary>
    /// Initializes a new instance of the <see cref="CastleHuntFeeGroupHandlerPlugIn"/> class.
    /// </summary>
    /// <param name="clientVersionProvider">The client version provider.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    public CastleHuntFeeGroupHandlerPlugIn(IClientVersionProvider clientVersionProvider, PlugInManager manager, ILoggerFactory loggerFactory)
        : base(clientVersionProvider, manager, loggerFactory)
    {
    }

    /// <inheritdoc/>
    public override bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public override byte Key => GroupKey;
}
