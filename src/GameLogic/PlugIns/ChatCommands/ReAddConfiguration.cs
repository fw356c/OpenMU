// <copyright file="ReAddConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// The configuration of the <see cref="ReAddChatCommandPlugIn"/>.
/// </summary>
public class ReAddConfiguration
{
    /// <summary>
    /// Gets or sets the money which the command costs.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ReAddConfiguration_MoneyCost_Name))]
    public int MoneyCost { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the command of a dark lord keeps its value.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.ReAddConfiguration_KeepCommand_Name))]
    public bool KeepCommand { get; set; } = true;
}
