// <copyright file="JewelBankGroupHandler.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.JewelBank;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Packet handler for the packets of the jewel bank (custom extension with the code 0xFA).
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.JewelBankGroupHandler_Name), Description = nameof(PlugInResources.JewelBankGroupHandler_Description), ResourceType = typeof(PlugInResources))]
[Guid("C3E85B17-4A92-4D6F-9B21-7E0A3C8D5F49")]
internal class JewelBankGroupHandler : GroupPacketHandlerPlugIn
{
    /// <summary>
    /// The group key.
    /// </summary>
    internal const byte GroupKey = 0xFA;

    /// <summary>
    /// Initializes a new instance of the <see cref="JewelBankGroupHandler"/> class.
    /// </summary>
    /// <param name="clientVersionProvider">The client version provider.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    public JewelBankGroupHandler(IClientVersionProvider clientVersionProvider, PlugInManager manager, ILoggerFactory loggerFactory)
        : base(clientVersionProvider, manager, loggerFactory)
    {
    }

    /// <inheritdoc/>
    public override bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public override byte Key => GroupKey;
}
