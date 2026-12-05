// <copyright file="AppearanceSerializerSeason2.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The appearance serializer for clients of season 2 up to season 4, which use 18 bytes like season 6,
/// but code the wings like the older versions.
/// </summary>
/// <remarks>
/// The two wing bits of the 6th byte hold the number of the first level wings (0 = elf, 1 = heaven, 2 = satan).
/// The value 3 means that there are no first level wings; then the lowest three bits of the 10th byte
/// tell the second level wing or the cape, if any. In season 6, the value 0 means "no wings", which the season 2
/// client shows as wings of elf.
/// To be verified with the 1.02c (season 2) client.
/// </remarks>
[Guid("C8D14E2B-6A3F-4B97-8E05-1F7A2C9D3B64")]
[PlugIn]
[Display(Name = nameof(PlugInResources.AppearanceSerializerSeason2_Name), Description = nameof(PlugInResources.AppearanceSerializerSeason2_Description), ResourceType = typeof(PlugInResources))]
[MinimumClient(2, 0, ClientLanguage.Invariant)]
public class AppearanceSerializerSeason2 : IAppearanceSerializer
{
    private const int WingLevelIndex = 5;
    private const byte WingLevelMask = 0b1100;
    private const int WingTypeIndex = 9;
    private const byte WingTypeMask = 0b111;
    private const int SmallWingIndex = 17;
    private const byte SmallWingMask = 0b1110_0000;

    private const byte NoFirstLevelWings = 0b11;

    private const byte WingsGroup = 12;
    private const byte CapeOfLordGroup = 13;
    private const short CapeOfLordNumber = 30;
    private const byte CapeOfLordType = 5;
    private const byte LowestSecondLevelWingNumber = 3;
    private const byte HighestSecondLevelWingNumber = 6;

    private readonly AppearanceSerializer _serializer = new();

    /// <inheritdoc/>
    public int NeededSpace => this._serializer.NeededSpace;

    /// <inheritdoc/>
    public void WriteAppearanceData(Span<byte> target, IAppearanceData appearance, bool useCache)
    {
        this._serializer.WriteAppearanceData(target, appearance, useCache);
        SetWings(target, appearance.EquippedItems.FirstOrDefault(item => item.ItemSlot == InventoryConstants.WingsSlot));
    }

    /// <inheritdoc/>
    public void InvalidateCache(IAppearanceData appearance) => this._serializer.InvalidateCache(appearance);

    private static void SetWings(Span<byte> target, ItemAppearance? wings)
    {
        target[WingLevelIndex] &= unchecked((byte)~WingLevelMask);
        target[WingTypeIndex] &= unchecked((byte)~WingTypeMask);
        target[SmallWingIndex] &= unchecked((byte)~SmallWingMask);

        var definition = wings?.Definition;
        var number = definition?.Group == WingsGroup ? definition.Number : -1;
        if (number is >= 0 and < LowestSecondLevelWingNumber)
        {
            target[WingLevelIndex] |= (byte)(number << 2);
            return;
        }

        target[WingLevelIndex] |= NoFirstLevelWings << 2;
        if (number is >= LowestSecondLevelWingNumber and <= HighestSecondLevelWingNumber)
        {
            target[WingTypeIndex] |= (byte)(number - LowestSecondLevelWingNumber + 1);
        }
        else if (definition is { Group: CapeOfLordGroup, Number: CapeOfLordNumber })
        {
            target[WingTypeIndex] |= CapeOfLordType;
        }
        else
        {
            // no wings, or wings which don't exist in season 2.
        }
    }
}
