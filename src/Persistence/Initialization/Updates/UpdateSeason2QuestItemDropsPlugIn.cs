// <copyright file="UpdateSeason2QuestItemDropsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Raises the drop chance of the items of the class quests (e.g. Scroll of Emperor, Broken Sword and Dark Stone) of a
/// Season 2 database from 0.1 % to 2 %. Only one of about 1,070 monsters dropped such an item before.
/// </summary>
/// <remarks>
/// A chance which was changed before, e.g. at the admin panel, is kept.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("72BBE73E-F854-43D7-8406-5E99141F9849")]
public class UpdateSeason2QuestItemDropsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: drop chance of quest items";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update raises the drop chance of the items of the class quests (Scroll of Emperor, Broken Sword, Tear of Elf, Soul Shard of Wizard, Ring of Honor, Dark Stone) from 0.1 % to 2 %. Chances which were changed before are kept.";

    /// <summary>
    /// The drop chance of the quest items.
    /// </summary>
    internal const double DropChance = 0.02;

    /// <summary>
    /// The drop chance which the shared data of season 6 defines.
    /// </summary>
    private const double PreviousDropChance = 0.001;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 23, 30, 0, DateTimeKind.Utc);

    /// <summary>
    /// Raises the drop chances of the quest items which still have the previous chance.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void RaiseDropChances(GameConfiguration gameConfiguration)
    {
        var dropGroups = gameConfiguration.Monsters
            .SelectMany(monster => monster.Quests)
            .SelectMany(quest => quest.RequiredItems)
            .Select(requirement => requirement.DropItemGroup)
            .OfType<DropItemGroup>();
        foreach (var dropGroup in dropGroups)
        {
            if (Math.Abs(dropGroup.Chance - PreviousDropChance) < 0.00001)
            {
                dropGroup.Chance = DropChance;
            }
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        RaiseDropChances(gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
