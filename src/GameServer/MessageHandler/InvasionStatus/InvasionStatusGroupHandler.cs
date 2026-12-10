// <copyright file="InvasionStatusGroupHandler.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.InvasionStatus;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The group handler of the packets of the invasion status, a custom extension of the open source client.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.InvasionStatusGroupHandler_Name), Description = nameof(PlugInResources.InvasionStatusGroupHandler_Description), ResourceType = typeof(PlugInResources))]
[Guid("3E9A6C52-7B18-4D4F-8C21-9F5B2D7E1A63")]
internal class InvasionStatusGroupHandler : GroupPacketHandlerPlugIn
{
    /// <summary>
    /// The group key.
    /// </summary>
    internal const byte GroupKey = 0xFC;

    /// <summary>
    /// Initializes a new instance of the <see cref="InvasionStatusGroupHandler"/> class.
    /// </summary>
    /// <param name="clientVersionProvider">The client version provider.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    public InvasionStatusGroupHandler(IClientVersionProvider clientVersionProvider, PlugInManager manager, ILoggerFactory loggerFactory)
        : base(clientVersionProvider, manager, loggerFactory)
    {
    }

    /// <inheritdoc/>
    public override bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public override byte Key => GroupKey;
}
