// <copyright file="SpotChatCommandArgs.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Arguments used by <see cref="SpotChatCommand"/>.
/// </summary>
public class SpotChatCommandArgs : ArgumentsBase
{
    /// <summary>
    /// The layout of a spot whose monsters spread out around its center.
    /// </summary>
    public const string NormalLayout = "normal";

    /// <summary>
    /// The layout of a spot whose monsters spawn and stay close together.
    /// </summary>
    public const string TightLayout = "junto";

    /// <summary>
    /// Gets or sets the number of the monster.
    /// </summary>
    [Argument("mob")]
    [ValueReference(ChatCommandValueReference.MonsterNumber)]
    public short MonsterNumber { get; set; }

    /// <summary>
    /// Gets or sets the quantity of monsters.
    /// </summary>
    [Argument("qtd")]
    [Range(1, 30)]
    public short Quantity { get; set; }

    /// <summary>
    /// Gets or sets the layout: normal or junto.
    /// </summary>
    [Argument("tipo", false)]
    [ValidValues(NormalLayout, TightLayout)]
    public string? Layout { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the spot is just a test, which isn't saved.
    /// </summary>
    [Argument("teste", false)]
    public bool IsTest { get; set; }
}
