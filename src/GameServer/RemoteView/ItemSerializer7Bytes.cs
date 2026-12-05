// <copyright file="ItemSerializer7Bytes.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The item serializer for the clients of season 1 up to season 4, which use items of 7 bytes.
/// </summary>
/// <remarks>
/// The 7 bytes are laid out like the first 7 bytes of the 12-byte items of later seasons, see <see cref="ItemSerializer"/>.
/// The last 5 bytes, which hold the sockets, were added later.
/// To be verified with the 1.02c (season 2) client.
/// </remarks>
[Guid("B5E3C1A7-9D24-4F6B-8E1A-3C7D2F9B4E60")]
[PlugIn]
[Display(Name = nameof(PlugInResources.ItemSerializer7Bytes_Name), Description = nameof(PlugInResources.ItemSerializer7Bytes_Description), ResourceType = typeof(PlugInResources))]
[MinimumClient(1, 0, ClientLanguage.Invariant)]
public class ItemSerializer7Bytes : IItemSerializer
{
    private readonly ItemSerializer _extendedSerializer = new();

    /// <inheritdoc/>
    public int NeededSpace => 7;

    /// <inheritdoc/>
    public int SerializeItem(Span<byte> target, Item item)
    {
        Span<byte> buffer = stackalloc byte[this._extendedSerializer.NeededSpace];
        this._extendedSerializer.SerializeItem(buffer, item);
        buffer[..this.NeededSpace].CopyTo(target);
        return this.NeededSpace;
    }

    /// <inheritdoc/>
    public Item DeserializeItem(Span<byte> source, GameConfiguration gameConfiguration, IContext persistenceContext)
    {
        Span<byte> buffer = stackalloc byte[this._extendedSerializer.NeededSpace];
        buffer.Fill(ItemSerializerHelper.NoSocket);
        source[..this.NeededSpace].CopyTo(buffer);
        return this._extendedSerializer.DeserializeItem(buffer, gameConfiguration, persistenceContext);
    }
}
