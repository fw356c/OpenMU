// <copyright file="AppearanceSerializerSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The appearance serializer for clients of season 2 up to season 4, which use the same 18 bytes as season 6.
/// </summary>
/// <remarks>
/// To be verified with the 1.02c (season 2) client.
/// </remarks>
[Guid("C8D14E2B-6A3F-4B97-8E05-1F7A2C9D3B64")]
[PlugIn]
[Display(Name = nameof(PlugInResources.AppearanceSerializerSeason2_Name), Description = nameof(PlugInResources.AppearanceSerializerSeason2_Description), ResourceType = typeof(PlugInResources))]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class AppearanceSerializerSeason2 : IAppearanceSerializer
{
    private readonly AppearanceSerializer _serializer = new();

    /// <inheritdoc/>
    public int NeededSpace => this._serializer.NeededSpace;

    /// <inheritdoc/>
    public void WriteAppearanceData(Span<byte> target, IAppearanceData appearance, bool useCache)
        => this._serializer.WriteAppearanceData(target, appearance, useCache);

    /// <inheritdoc/>
    public void InvalidateCache(IAppearanceData appearance) => this._serializer.InvalidateCache(appearance);
}
