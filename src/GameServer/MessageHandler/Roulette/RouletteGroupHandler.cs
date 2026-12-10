// <copyright file="RouletteGroupHandler.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Roulette;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The group handler of the packets of the roulette, a custom extension of the open source client.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.RouletteGroupHandler_Name), Description = nameof(PlugInResources.RouletteGroupHandler_Description), ResourceType = typeof(PlugInResources))]
[Guid("8B4D2E61-7C35-4F9A-A1E8-3D6B9C2F5A17")]
internal class RouletteGroupHandler : GroupPacketHandlerPlugIn
{
    /// <summary>
    /// The group key.
    /// </summary>
    internal const byte GroupKey = 0xFB;

    /// <summary>
    /// Initializes a new instance of the <see cref="RouletteGroupHandler"/> class.
    /// </summary>
    /// <param name="clientVersionProvider">The client version provider.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    public RouletteGroupHandler(IClientVersionProvider clientVersionProvider, PlugInManager manager, ILoggerFactory loggerFactory)
        : base(clientVersionProvider, manager, loggerFactory)
    {
    }

    /// <inheritdoc/>
    public override bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public override byte Key => GroupKey;
}
