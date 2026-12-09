// <copyright file="QuizQuestion.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

/// <summary>
/// A question of the quiz with its answer.
/// </summary>
public class QuizQuestion
{
    /// <summary>
    /// Gets or sets the question.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.QuizQuestion_Question_Name))]
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the answer; upper and lower case and accents don't matter.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.QuizQuestion_Answer_Name))]
    public string Answer { get; set; } = string.Empty;
}
