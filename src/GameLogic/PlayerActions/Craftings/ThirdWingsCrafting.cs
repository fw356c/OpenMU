// <copyright file="ThirdWingsCrafting.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Craftings;

using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;

/// <summary>
/// Crafting for Third Wings.
/// </summary>
public class ThirdWingsCrafting : SimpleItemCraftingHandler
{
    /// <summary>
    /// The number of the option which recovers health.
    /// </summary>
    private const int HealthRecoverOptionNumber = 0b00;

    /// <summary>
    /// The number of the option with the main additional damage of the class.
    /// </summary>
    private const int MainOptionNumber = 0b11;

    /// <summary>
    /// The number of the option with additional defense, or the second additional damage of the class.
    /// </summary>
    private const int SecondaryOptionNumber = 0b10;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThirdWingsCrafting"/> class.
    /// </summary>
    /// <param name="settings">The settings.</param>
    public ThirdWingsCrafting(SimpleCraftingSettings settings)
        : base(settings)
    {
    }

    /// <inheritdoc/>
    protected override void AddRandomItemOption(Item resultItem, Player player, byte successRate)
    {
        var options = resultItem.Definition!.PossibleItemOptions
            .SelectMany(o => o.PossibleOptions)
            .Where(p => p.OptionType == ItemOptionTypes.Option)
            .ToList();
        if (options.Count > 0)
        {
            (int chance1, int level) = Rand.NextInt(0, 4) switch
            {
                0 => (0, 0),
                1 => (12, 1),
                2 => (6, 2),
                _ => (3, 3),
            }; // From 400 created wings about 0+12+6+3=21 (~5%) will have item option

            if (Rand.NextRandomBool(chance1))
            {
                var link = player.PersistenceContext.CreateNew<ItemOptionLink>();
                link.Level = level;
                (int chance2, int number) = Rand.NextRandomBool()
                    ? (40, MainOptionNumber)
                    : (30, SecondaryOptionNumber);

                var selectedNumber = Rand.NextRandomBool(chance2) ? number : HealthRecoverOptionNumber;
                link.ItemOption = options.FirstOrDefault(p => p.Number == selectedNumber) ?? options[0];

                resultItem.ItemOptions.Add(link);
            }
        }
    }
}
