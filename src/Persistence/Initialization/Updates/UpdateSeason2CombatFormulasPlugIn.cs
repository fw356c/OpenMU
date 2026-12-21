// <copyright file="UpdateSeason2CombatFormulasPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives a Season 2 database the combat formulas of the MuAegis server, which suit characters with up to 32767 points in
/// each stat: the skill damage of the dark knight (200% + energy / 15) and the dark lord (200% + energy / 20) up to 500%, the
/// defense, the defense rate, the attack rates and the speeds of the classes, the soul barrier with agility / 30 up to 40%,
/// and the swell life as 10% + vitality / 70 + energy / 90 of the maximum health, up to 50%.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2CombatFormulasPlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.UpdateSeason2CombatFormulasPlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("2A7D4E91-8C35-4B62-9F10-6E3B8D5C1A47")]
public class UpdateSeason2CombatFormulasPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2 combat formulas";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update gives the classes the combat formulas of the MuAegis server for characters with up to 32767 points in each stat: skill damage of the dark knight and the dark lord up to 500%, defense, defense rate, attack rates, speeds, soul barrier and swell life.";

    /// <summary>
    /// The highest skill multiplier of the dark knight and the dark lord (500%).
    /// </summary>
    internal const float MaximumSkillMultiplier = 5f;

    /// <summary>
    /// The highest damage decrement of the soul barrier (40%).
    /// </summary>
    internal const float MaximumSoulBarrier = 0.4f;

    /// <summary>
    /// The highest multiplier of the maximum health by the swell life (+50%).
    /// </summary>
    internal const float MaximumSwellLife = 1.5f;

    // The class families (the number of the class / 4).
    private const int DarkWizard = 0;
    private const int DarkKnight = 1;
    private const int FairyElf = 2;
    private const int MagicGladiator = 3;
    private const int DarkLord = 4;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Applies the formulas.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void ApplyFormulas(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Attributes.FirstOrDefault(a => a == Stats.SkillMultiplier) is { } skillMultiplier)
        {
            skillMultiplier.MaximumValue = MaximumSkillMultiplier;
        }

        foreach (var characterClass in gameConfiguration.CharacterClasses)
        {
            switch (characterClass.Number / 4)
            {
                case DarkWizard:
                    SetOperand(characterClass, Stats.DefenseBase, Stats.TotalAgility, 1f / 5);
                    SetOperand(characterClass, Stats.DefenseRatePvm, Stats.TotalAgility, 1f / 6);
                    SetOperand(characterClass, Stats.AttackRatePvp, Stats.TotalAgility, 1f);
                    SetOperand(characterClass, Stats.AttackRatePvp, Stats.TotalLevel, 5f / 4);
                    break;
                case DarkKnight:
                    SetOperand(characterClass, Stats.SkillMultiplier, Stats.TotalEnergy, 1f / 1500);
                    SetOperand(characterClass, Stats.DefenseBase, Stats.TotalAgility, 1f / 5);
                    SetOperand(characterClass, Stats.DefenseRatePvm, Stats.TotalAgility, 1f / 5);
                    SetOperand(characterClass, Stats.AttackSpeed, Stats.TotalAgility, 1f / 10);
                    SetOperand(characterClass, Stats.AttackRatePvp, Stats.TotalLevel, 2f);
                    break;
                case FairyElf:
                    SetOperand(characterClass, Stats.DefenseBase, Stats.TotalAgility, 1f / 7);
                    SetOperand(characterClass, Stats.AttackSpeed, Stats.TotalAgility, 1f / 35);
                    SetOperand(characterClass, Stats.MagicSpeed, Stats.TotalAgility, 1f / 35);
                    break;
                case MagicGladiator:
                    SetOperand(characterClass, Stats.DefenseBase, Stats.TotalAgility, 1f / 4);
                    break;
                case DarkLord:
                    SetOperand(characterClass, Stats.SkillMultiplier, Stats.TotalEnergy, 1f / 2000);
                    SetOperand(characterClass, Stats.DefenseBase, Stats.TotalAgility, 1f / 6);
                    SetOperand(characterClass, Stats.DefenseRatePvm, Stats.TotalAgility, 1f / 5);
                    SetOperand(characterClass, Stats.AttackRatePvm, Stats.TotalAgility, 3f);
                    SetOperand(characterClass, Stats.AttackRatePvm, Stats.TotalStrength, 1f / 4);
                    break;
                default:
                    // The other classes aren't part of season 2.
                    break;
            }
        }

        if (gameConfiguration.MagicEffects.FirstOrDefault(e => e.Number == (short)MagicEffectNumber.SoulBarrier) is { } soulBarrier
            && soulBarrier.PowerUpDefinitions.FirstOrDefault(p => p.TargetAttribute == Stats.SoulBarrierReceiveDecrement)?.Boost is { } barrier)
        {
            // 10% + agility / 30 + energy / 200, up to 40%.
            if (barrier.RelatedValues.FirstOrDefault(r => r.InputAttribute == Stats.TotalAgility) is { } perAgility)
            {
                perAgility.InputOperand = 1f / 3000;
            }

            barrier.MaximumValue = MaximumSoulBarrier;
        }

        if (gameConfiguration.MagicEffects.FirstOrDefault(e => e.Number == (short)MagicEffectNumber.IncreaseHealth) is { } swellLife
            && swellLife.PowerUpDefinitions.FirstOrDefault() is { Boost: { } boost } powerUp)
        {
            // A multiplier of the maximum health: 1.1 + vitality / 7000 + energy / 9000, up to 1.5.
            powerUp.TargetAttribute = Stats.MaximumHealth.GetPersistent(gameConfiguration);
            boost.ConstantValue.Value = 1.1f;
            boost.ConstantValue.AggregateType = AggregateType.Multiplicate;
            boost.MaximumValue = MaximumSwellLife;
            foreach (var related in boost.RelatedValues.ToList())
            {
                boost.RelatedValues.Remove(related);
            }

            boost.RelatedValues.Add(CreateRelationship(context, gameConfiguration, Stats.TotalVitality, 1f / 7000));
            boost.RelatedValues.Add(CreateRelationship(context, gameConfiguration, Stats.TotalEnergy, 1f / 9000));
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        ApplyFormulas(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }

    private static void SetOperand(CharacterClass characterClass, AttributeDefinition target, AttributeDefinition input, float operand)
    {
        foreach (var relationship in characterClass.AttributeCombinations.Where(r => r.TargetAttribute == target && r.InputAttribute == input))
        {
            relationship.InputOperand = operand;
        }
    }

    private static AttributeRelationship CreateRelationship(IContext context, GameConfiguration gameConfiguration, AttributeDefinition input, float operand)
    {
        var relationship = context.CreateNew<AttributeRelationship>();
        relationship.InputAttribute = input.GetPersistent(gameConfiguration);
        relationship.InputOperator = InputOperator.Multiply;
        relationship.InputOperand = operand;
        return relationship;
    }
}
