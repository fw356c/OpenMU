// <copyright file="QuizConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Rewards;

/// <summary>
/// The configuration of the <see cref="QuizPlugIn"/>.
/// </summary>
public class QuizConfiguration : PeriodicTaskConfiguration
{
    /// <summary>
    /// Gets or sets the questions; one of them is drawn for each quiz.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.QuizConfiguration_Questions_Name))]
    public IList<QuizQuestion> Questions { get; set; } = new List<QuizQuestion>();

    /// <summary>
    /// Gets or sets the rewards of the winner; one of them is drawn by their weights.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.QuizConfiguration_Rewards_Name))]
    public IList<RewardItem> Rewards { get; set; } = new List<RewardItem>();

    /// <summary>
    /// Creates the default configuration of the former server: a quiz at ten minutes past each hour, announced a minute
    /// before, which lasts three minutes; the winner gets a jewel of bless, soul or chaos.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static QuizConfiguration CreateDefault() => new()
    {
        Timetable = Enumerable.Range(0, 24).Select(hour => new TimeOnly(hour, 9)).ToList(),
        PreStartMessageDelay = TimeSpan.FromMinutes(1),
        TaskDuration = TimeSpan.FromMinutes(3),
        Rewards =
        [
            new() { ItemGroup = 14, ItemNumber = 13 },
            new() { ItemGroup = 14, ItemNumber = 14 },
            new() { ItemGroup = 12, ItemNumber = 15 },
        ],
        Questions =
        [
        new() { Question = "Quantos planetas tem o sistema solar?", Answer = "8" },
        new() { Question = "Qual o maior oceano do mundo?", Answer = "Pacifico" },
        new() { Question = "Qual o pais mais populoso do mundo?", Answer = "China" },
        new() { Question = "Qual o animal terrestre mais rapido do mundo?", Answer = "Guepardo" },
        new() { Question = "Quantos lados tem um hexagono?", Answer = "6" },
        new() { Question = "Qual o metal mais abundante na crosta terrestre?", Answer = "Aluminio" },
        new() { Question = "Em que continente fica o Egito?", Answer = "Africa" },
        new() { Question = "Qual o rio mais longo do mundo?", Answer = "Nilo" },
        new() { Question = "Quantos ossos tem o corpo humano adulto?", Answer = "206" },
        new() { Question = "Qual o pais que tem mais copas do mundo de futebol?", Answer = "Brasil" },
        new() { Question = "Qual o menor pais do mundo?", Answer = "Vaticano" },
        new() { Question = "De que material e feita a Torre Eiffel?", Answer = "Ferro" },
        new() { Question = "Quantos continentes tem o planeta Terra?", Answer = "7" },
        new() { Question = "Qual o planeta mais proximo do Sol?", Answer = "Mercurio" },
        new() { Question = "Qual o idioma mais falado no mundo?", Answer = "Mandarin" },
        new() { Question = "Quantas cordas tem um violao classico?", Answer = "6" },
        new() { Question = "Qual o maior deserto do mundo?", Answer = "Saara" },
        new() { Question = "Qual e a capital da Australia?", Answer = "Camberra" },
        new() { Question = "Quantos jogadores tem um time de futebol em campo?", Answer = "11" },
        new() { Question = "Qual o elemento quimico com simbolo Au?", Answer = "Ouro" },
        new() { Question = "Qual o osso mais longo do corpo humano?", Answer = "Femur" },
        new() { Question = "Quantas horas tem um dia?", Answer = "24" },
        new() { Question = "Qual o pais que inventou o futebol?", Answer = "Inglaterra" },
        new() { Question = "Qual e a capital do Japao?", Answer = "Toquio" },
        new() { Question = "Quantos minutos tem uma hora?", Answer = "60" },
        new() { Question = "Qual o maior planeta do sistema solar?", Answer = "Jupiter" },
        new() { Question = "De que cor e o sangue oxigenado?", Answer = "Vermelho" },
        new() { Question = "Qual o pais que inventou a pizza?", Answer = "Italia" },
        new() { Question = "Quantas semanas tem um ano?", Answer = "52" },
        new() { Question = "Qual e a moeda do Japao?", Answer = "Iene" },
        ],
    };
}
