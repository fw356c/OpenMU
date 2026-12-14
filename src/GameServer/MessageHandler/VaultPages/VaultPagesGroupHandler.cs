// <copyright file="VaultPagesGroupHandler.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.VaultPages;

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The group handler of the packets of the vault pages, a custom extension of the open source client.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.VaultPagesGroupHandler_Name), Description = nameof(PlugInResources.VaultPagesGroupHandler_Description), ResourceType = typeof(PlugInResources))]
[Guid("3F8A1D62-9B47-4C05-A8E3-6D2B7F4C1E90")]
internal class VaultPagesGroupHandler : GroupPacketHandlerPlugIn
{
    /// <summary>
    /// The group key.
    /// </summary>
    internal const byte GroupKey = 0xFD;

    /// <summary>
    /// Initializes a new instance of the <see cref="VaultPagesGroupHandler"/> class.
    /// </summary>
    /// <param name="clientVersionProvider">The client version provider.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    public VaultPagesGroupHandler(IClientVersionProvider clientVersionProvider, PlugInManager manager, ILoggerFactory loggerFactory)
        : base(clientVersionProvider, manager, loggerFactory)
    {
    }

    /// <inheritdoc/>
    public override bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public override byte Key => GroupKey;
}
