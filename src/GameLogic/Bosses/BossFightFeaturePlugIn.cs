// <copyright file="BossFightFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bosses;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The rules of the boss fights: bosses hit all players around them from time to time, their drop goes to the party
/// which dealt the most damage, and their hits wear out items and pets only up to a limit.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.BossFightFeaturePlugIn_Name), Description = nameof(PlugInResources.BossFightFeaturePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("5A0C7E92-41D8-4B36-9F1E-D27B6C3A8E45")]
public class BossFightFeaturePlugIn : IFeaturePlugIn, ISupportCustomConfiguration<BossFightConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc />
    public BossFightConfiguration? Configuration { get; set; }

    /// <summary>
    /// Gets the active configuration and the rules of the monster, if the monster is a boss.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <param name="monsterNumber">The number of the monster.</param>
    /// <returns>The configuration and the rules; <c>null</c>, if it's no boss or the feature is deactivated.</returns>
    public static (BossFightConfiguration Configuration, BossFightMonster Monster)? GetRules(IGameContext gameContext, short monsterNumber)
    {
        if (gameContext.FeaturePlugIns.GetPlugIn<BossFightFeaturePlugIn>() is not { } plugIn)
        {
            return null;
        }

        var configuration = plugIn.Configuration ??= new BossFightConfiguration();
        foreach (var monster in configuration.Monsters)
        {
            if (monster.MonsterNumber == monsterNumber)
            {
                return (configuration, monster);
            }
        }

        return null;
    }

    /// <inheritdoc />
    public object CreateDefaultConfig()
    {
        return new BossFightConfiguration();
    }
}
