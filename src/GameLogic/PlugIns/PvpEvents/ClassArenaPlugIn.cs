// <copyright file="ClassArenaPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PvpEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The class arenas: like the <see cref="ArenaPlugIn"/>, but each round is only for one class, by
/// <see cref="ArenaConfiguration.RoundClasses"/>.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ClassArenaPlugIn_Name), Description = nameof(PlugInResources.ClassArenaPlugIn_Description), ResourceType = typeof(PlugInResources))]
[System.Runtime.InteropServices.Guid("7E1C9A35-B6D4-4F82-A3E9-1C5B8D2F6A47")]
public class ClassArenaPlugIn : ArenaPlugIn
{
    private const int ClassesPerGeneration = 4;

    /// <inheritdoc />
    public override string EventName => "Arena de classe";

    /// <inheritdoc />
    public override string JoinCommand => ArenaChatCommandPlugIn.ClassArenaCommand;

    /// <inheritdoc />
    public override object CreateDefaultConfig() => ArenaConfiguration.CreateClassArenas();

    /// <summary>
    /// Gets the class of the round which starts now, by the order of the timetable; <c>null</c> for all classes.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The number of the first generation class.</returns>
    public byte? GetClassOfCurrentRound(IGameContext gameContext)
    {
        if (this.Configuration is not { RoundClasses.Count: > 0 } configuration || configuration.Timetable.Count == 0)
        {
            return null;
        }

        var now = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, gameContext.ServerTimeZone));
        var round = configuration.Timetable
            .Select((time, index) => (Time: time, Index: index))
            .OrderBy(t => Math.Abs((now - t.Time).TotalMinutes) is var minutes && minutes > 720 ? 1440 - minutes : minutes)
            .First().Index;
        return configuration.RoundClasses[round % configuration.RoundClasses.Count];
    }

    /// <inheritdoc />
    protected override bool MayTakePart(Player player, PvpEventState state)
    {
        var roundClass = this.GetClassOfCurrentRound(state.Context);
        return roundClass is null
               || player.SelectedCharacter?.CharacterClass?.Number / ClassesPerGeneration == roundClass / ClassesPerGeneration;
    }
}
