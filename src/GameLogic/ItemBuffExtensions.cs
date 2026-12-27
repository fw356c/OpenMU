// <copyright file="ItemBuffExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// Extensions for the buffs of consumed items, e.g. seals, scrolls and elixirs: magic effects with a duration and
/// power-ups (<see cref="ItemDefinition.ConsumeEffect"/>).
/// </summary>
/// <remarks>
/// A buff of the same kind (<see cref="MagicEffectDefinition.SubType"/>) replaces the active one, like in the
/// original game, whose client warns about it before a buff item of the cash shop storage is used. E.g. the Seals of
/// Ascension, Wealth, Healing and Sustenance replace each other, while the Seal of Divinity is a kind of its own.
/// The character keeps the buff until it ends (<see cref="CharacterMagicEffect"/>), also while it's offline, and gets
/// it again when it enters the world. A buff which stops by death (<see cref="MagicEffectDefinition.StopByDeath"/>)
/// is forgotten when the character dies.
/// </remarks>
public static class ItemBuffExtensions
{
    /// <summary>
    /// Gets the duration of the buff of a consumed item.
    /// </summary>
    /// <param name="definition">The definition of the effect.</param>
    /// <returns>The duration; <c>null</c>, if the effect is no buff, because it has no duration or no power-ups.</returns>
    public static TimeSpan? GetItemBuffDuration(this MagicEffectDefinition definition)
    {
        var seconds = definition.Duration?.ConstantValue.Value ?? 0;
        if (seconds <= 0 || !definition.PowerUpDefinitions.Any(p => p.Boost is not null && p.TargetAttribute is not null))
        {
            return null;
        }

        return TimeSpan.FromSeconds(seconds);
    }

    /// <summary>
    /// Determines whether the item applies a buff when it's consumed, see <see cref="GetItemBuffDuration"/>.
    /// </summary>
    /// <param name="definition">The item definition.</param>
    /// <returns><c>true</c>, if the item applies a buff.</returns>
    public static bool IsBuffItem(this ItemDefinition definition)
    {
        return definition.ConsumeEffect?.GetItemBuffDuration() is not null;
    }

    /// <summary>
    /// Applies the buff of a consumed item to the player for the specified duration, and lets the character keep it
    /// until it ends.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="definition">The definition of the effect.</param>
    /// <param name="duration">The duration.</param>
    /// <returns><c>true</c>, if the buff was applied.</returns>
    public static async ValueTask<bool> ApplyItemBuffAsync(this Player player, MagicEffectDefinition definition, TimeSpan duration)
    {
        if (!player.CanApplyItemBuff(definition, duration))
        {
            return false;
        }

        await player.RunPersistenceExclusiveAsync(() => player.KeepItemBuffAsync(definition, DateTime.UtcNow + duration)).ConfigureAwait(false);
        return await player.AddItemBuffEffectAsync(definition, duration).ConfigureAwait(false);
    }

    /// <summary>
    /// Determines whether the buff can be applied to the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="definition">The definition of the effect.</param>
    /// <param name="duration">The duration.</param>
    /// <returns><c>true</c>, if the buff can be applied.</returns>
    public static bool CanApplyItemBuff(this Player player, MagicEffectDefinition definition, TimeSpan duration)
    {
        return player.Attributes is not null
               && duration > TimeSpan.Zero
               && definition.GetItemBuffDuration() is not null;
    }

    /// <summary>
    /// Lets the selected character keep the buff until the specified time. The buff of the same kind which it kept
    /// before is replaced. The caller holds the persistence lock of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="definition">The definition of the effect.</param>
    /// <param name="validUntil">The timestamp (UTC) when the buff ends.</param>
    /// <returns>The task.</returns>
    public static async ValueTask KeepItemBuffAsync(this Player player, MagicEffectDefinition definition, DateTime validUntil)
    {
        if (player.SelectedCharacter is not { } character)
        {
            return;
        }

        await player.ForgetItemBuffsAsync(character, kept => kept.SubType == definition.SubType).ConfigureAwait(false);
        var keptEffect = player.PersistenceContext.CreateNew<CharacterMagicEffect>();
        keptEffect.Definition = definition;
        keptEffect.ValidUntil = validUntil;
        character.MagicEffects.Add(keptEffect);
    }

    /// <summary>
    /// Adds the effect of the buff to the player, replacing the active effect of the same kind.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="definition">The definition of the effect.</param>
    /// <param name="duration">The duration.</param>
    /// <returns><c>true</c>, if the effect was added.</returns>
    public static async ValueTask<bool> AddItemBuffEffectAsync(this Player player, MagicEffectDefinition definition, TimeSpan duration)
    {
        if (player.Attributes is not { } attributes || duration <= TimeSpan.Zero)
        {
            return false;
        }

        var boosts = definition.PowerUpDefinitions
            .Where(def => def.Boost is not null && def.TargetAttribute is not null)
            .Select(def => new MagicEffect.ElementWithTarget(attributes.CreateElement(def), def.TargetAttribute!))
            .ToArray();
        if (boosts.Length == 0)
        {
            return false;
        }

        if (player.MagicEffectList.TryGetActiveEffectOfSubType(definition.SubType) is { } existingEffect)
        {
            await existingEffect.DisposeAsync().ConfigureAwait(false);
        }

        await player.MagicEffectList.AddEffectAsync(new MagicEffect(duration, definition, boosts)).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Applies the buffs which the selected character kept, when it enters the world, with the time they have left.
    /// The ones which ended in the meantime are forgotten.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The task.</returns>
    public static async ValueTask RestoreItemBuffsAsync(this Player player)
    {
        if (player.SelectedCharacter is not { MagicEffects: { Count: > 0 } } character)
        {
            return;
        }

        var utcNow = DateTime.UtcNow;
        var keptEffects = await player.RunPersistenceExclusiveAsync(async () =>
        {
            foreach (var ended in character.MagicEffects.Where(kept => kept.Definition is null || kept.ValidUntil <= utcNow).ToList())
            {
                character.MagicEffects.Remove(ended);
                await player.PersistenceContext.DeleteAsync(ended).ConfigureAwait(false);
            }

            return character.MagicEffects.Select(kept => (Definition: kept.Definition!, kept.ValidUntil)).ToList();
        }).ConfigureAwait(false);

        foreach (var (definition, validUntil) in keptEffects)
        {
            await player.AddItemBuffEffectAsync(definition, validUntil - utcNow).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Forgets the kept buffs which stop by death, when the character died.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The task.</returns>
    public static async ValueTask ForgetItemBuffsStoppedByDeathAsync(this Player player)
    {
        if (player.SelectedCharacter is not { MagicEffects: { } keptEffects } character
            || !keptEffects.Any(kept => kept.Definition?.StopByDeath is true))
        {
            return;
        }

        await player.RunPersistenceExclusiveAsync(() => player.ForgetItemBuffsAsync(character, kept => kept.StopByDeath)).ConfigureAwait(false);
    }

    private static async ValueTask ForgetItemBuffsAsync(this Player player, Character character, Func<MagicEffectDefinition, bool> predicate)
    {
        foreach (var forgotten in character.MagicEffects.Where(kept => kept.Definition is { } definition && predicate(definition)).ToList())
        {
            character.MagicEffects.Remove(forgotten);
            await player.PersistenceContext.DeleteAsync(forgotten).ConfigureAwait(false);
        }
    }
}
