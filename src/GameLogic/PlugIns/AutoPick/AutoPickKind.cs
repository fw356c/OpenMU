// <copyright file="AutoPickKind.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutoPick;

/// <summary>
/// The kind of drops of a category of the automatic pick up.
/// </summary>
public enum AutoPickKind
{
    /// <summary>
    /// The items of one item definition.
    /// </summary>
    Item,

    /// <summary>
    /// Money.
    /// </summary>
    Money,

    /// <summary>
    /// Excellent items.
    /// </summary>
    Excellent,

    /// <summary>
    /// Ancient items.
    /// </summary>
    Ancient,
}
