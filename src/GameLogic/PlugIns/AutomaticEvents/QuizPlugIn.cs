// <copyright file="QuizPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Rewards;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The automatic quiz: at the times of its timetable, a question is drawn and announced every minute; the first player
/// who sends the right answer with /resp wins a reward.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.QuizPlugIn_Name), Description = nameof(PlugInResources.QuizPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("E4B7C2D9-3A16-4F58-9D02-6B1E8A5C7F34")]
public class QuizPlugIn : PeriodicTaskBasePlugIn<QuizConfiguration, QuizGameServerState>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    private static readonly TimeSpan AnnouncementInterval = TimeSpan.FromMinutes(1);

    private readonly Lock _answerLock = new();

    /// <summary>
    /// Normalizes an answer, so that upper and lower case, accents and surrounding spaces don't matter.
    /// </summary>
    /// <param name="answer">The answer.</param>
    /// <returns>The normalized answer.</returns>
    public static string Normalize(string answer)
    {
        var decomposed = answer.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            builder.Append(character);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <inheritdoc />
    public object CreateDefaultConfig() => QuizConfiguration.CreateDefault();

    /// <summary>
    /// Checks the answer of a player; the first right answer wins the quiz.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="answer">The answer.</param>
    /// <returns>The async task.</returns>
    public async ValueTask AnswerAsync(Player player, string answer)
    {
        var state = this.GetStateByGameContext(player.GameContext);
        if (state.Question is not { } question)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.QuizNotRunning)).ConfigureAwait(false);
            return;
        }

        lock (this._answerLock)
        {
            if (state.Question != question || Normalize(answer) != Normalize(question.Answer))
            {
                question = null;
            }
            else
            {
                state.Question = null;
            }
        }

        if (question is null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.QuizWrongAnswer)).ConfigureAwait(false);
            return;
        }

        // The quiz ends with the next execution of the task.
        state.NextRunUtc = DateTime.UtcNow;
        var reward = (this.Configuration?.Rewards ?? []).DrawByWeight();
        var itemName = reward is null ? null : await player.TryGiveRewardAsync(reward).ConfigureAwait(false);
        await player.GameContext.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.QuizWinner), player.Name, question.Answer).ConfigureAwait(false);
        if (itemName is not null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.EventRewardReceived), itemName).ConfigureAwait(false);
        }
        else if (reward is not null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.EventRewardInventoryFull)).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public override async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        await base.ExecuteTaskAsync(gameContext).ConfigureAwait(false);
        var state = this.GetStateByGameContext(gameContext);
        if (state.State == PeriodicTaskState.Started && state.Question is { } question && DateTime.UtcNow - state.LastAnnouncementUtc >= AnnouncementInterval)
        {
            state.LastAnnouncementUtc = DateTime.UtcNow;
            await gameContext.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.QuizQuestion), question.Question).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    protected override QuizGameServerState CreateState(IGameContext gameContext) => new(gameContext);

    /// <inheritdoc />
    protected override ValueTask OnPrepareEventAsync(QuizGameServerState state) => ValueTask.CompletedTask;

    /// <inheritdoc />
    protected override async ValueTask OnPreparedAsync(QuizGameServerState state)
    {
        var minutes = (int)Math.Ceiling((this.Configuration?.PreStartMessageDelay ?? TimeSpan.Zero).TotalMinutes);
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.QuizStartsSoon), minutes).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnStartedAsync(QuizGameServerState state)
    {
        var questions = this.Configuration?.Questions ?? [];
        if (questions.Count == 0)
        {
            state.NextRunUtc = DateTime.UtcNow;
            return;
        }

        state.Question = questions[Rand.NextInt(0, questions.Count)];
        state.LastAnnouncementUtc = DateTime.UtcNow;
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, nameof(PlayerMessage.QuizQuestion), state.Question.Question).ConfigureAwait(false);
        await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.QuizHowToAnswer)).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFinishedAsync(QuizGameServerState state)
    {
        if (state.Question is { } question)
        {
            state.Question = null;
            await state.Context.ShowGlobalLocalizedMessageAsync(MessageType.BlueNormal, nameof(PlayerMessage.QuizNoWinner), question.Answer).ConfigureAwait(false);
        }
    }
}
