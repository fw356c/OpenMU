// <copyright file="WingTalismans.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Craftings;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;

/// <summary>
/// The talismans of the wings: put into a mix of wings of the chaos machine, the mix makes the wing of the talisman
/// instead of a random one of its wings.
/// </summary>
public static class WingTalismans
{
    /// <summary>
    /// The item group of the talismans.
    /// </summary>
    public const byte TalismanGroup = 13;

    /// <summary>
    /// The item group of the wings.
    /// </summary>
    public const byte WingGroup = 12;

    /// <summary>
    /// The talismans of the wings of the first level, by their number, and the number of their wing.
    /// </summary>
    public static readonly IReadOnlyDictionary<short, short> FirstWings = new Dictionary<short, short>
    {
        { 83, 2 }, // Wings of Satan
        { 84, 1 }, // Wings of Heaven
        { 85, 0 }, // Wings of Elf
    };

    /// <summary>
    /// The talismans of the wings of the second level, by their number, and the number of their wing.
    /// </summary>
    public static readonly IReadOnlyDictionary<short, short> SecondWings = new Dictionary<short, short>
    {
        { 88, 5 }, // Wings of Dragon
        { 89, 4 }, // Wings of Soul
        { 90, 3 }, // Wings of Spirits
        { 92, 6 }, // Wings of Darkness
    };

    /// <summary>
    /// The talismans of the wings of the third level, by their number, and the number of their wing.
    /// </summary>
    public static readonly IReadOnlyDictionary<short, short> ThirdWings = new Dictionary<short, short>
    {
        { 200, 36 }, // Wing of Storm
        { 201, 37 }, // Wing of Eternal
        { 202, 38 }, // Wing of Illusion
        { 203, 39 }, // Wing of Ruin
        { 87, 40 }, // Cape of Emperor
    };

    /// <summary>
    /// Gets the result of a mix which the talisman in the mix chooses.
    /// </summary>
    /// <param name="requiredItems">The items in the mix.</param>
    /// <param name="resultItems">The possible results of the mix.</param>
    /// <returns>The result of the wing of the talisman; <c>null</c>, if the mix has no talisman of one of its wings.</returns>
    public static ItemCraftingResultItem? ChosenResult(IEnumerable<CraftingRequiredItemLink> requiredItems, IEnumerable<ItemCraftingResultItem> resultItems)
    {
        var results = resultItems.ToList();
        foreach (var definition in requiredItems.SelectMany(r => r.Items).Select(i => i.Definition).OfType<ItemDefinition>().Where(d => d.Group == TalismanGroup))
        {
            if (WingOf(definition.Number) is { } wingNumber
                && results.FirstOrDefault(r => r.ItemDefinition is { Group: WingGroup } wing && wing.Number == wingNumber) is { } result)
            {
                return result;
            }
        }

        return null;
    }

    private static short? WingOf(short talismanNumber)
    {
        if (FirstWings.TryGetValue(talismanNumber, out var wing)
            || SecondWings.TryGetValue(talismanNumber, out wing)
            || ThirdWings.TryGetValue(talismanNumber, out wing))
        {
            return wing;
        }

        return null;
    }
}
