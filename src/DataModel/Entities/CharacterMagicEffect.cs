// <copyright file="CharacterMagicEffect.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Entities;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// A magic effect of a consumed item which a character keeps until a point in time, also while it's offline,
/// e.g. the buff of a seal which was bought for 7 days. The game server applies it again when the character enters
/// the world.
/// </summary>
public class CharacterMagicEffect
{
    /// <summary>
    /// Gets or sets the definition of the effect.
    /// </summary>
    [Required]
    public virtual MagicEffectDefinition? Definition { get; set; }

    /// <summary>
    /// Gets or sets the timestamp (UTC) when the effect ends.
    /// </summary>
    public DateTime ValidUntil { get; set; }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{this.Definition} (until {this.ValidUntil:u})";
    }
}
