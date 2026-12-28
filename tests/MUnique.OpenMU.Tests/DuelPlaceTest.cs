// <copyright file="DuelPlaceTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Duel;
using MUnique.OpenMU.GameLogic.PlugIns;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests where a duel takes place: in the duel arena, or where the players are.
/// </summary>
[TestFixture]
public class DuelPlaceTest
{
    private const int Fee = 30000;
    private const int StartMoney = 100000;
    private static readonly TimeSpan Countdown = TimeSpan.FromSeconds(5.5);

    /// <summary>
    /// Without the arena, the players stay where they are, pay when the duel starts, and respawn at their spots.
    /// An active plug-in doesn't help when the map of the arena is inactive.
    /// </summary>
    /// <param name="arenaPlugIn">Whether the plug-in of the arena is active.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async Task DuelInPlaceAsync(bool arenaPlugIn)
    {
        var (requester, opponent) = await CreateDuelistsAsync(arenaPlugIn, isArenaMapActive: !arenaPlugIn).ConfigureAwait(false);
        var map = requester.CurrentMap;
        requester.Position = new(120, 130);

        var room = await StartDuelAsync(requester, opponent).ConfigureAwait(false);
        Assert.That(requester.Money, Is.EqualTo(StartMoney), "The fee isn't taken before the duel starts");
        await Task.Delay(Countdown).ConfigureAwait(false);

        var gate = room.GetSpawnGate(requester)!;
        Assert.Multiple(() =>
        {
            Assert.That(room.IsInPlace, Is.True);
            Assert.That(room.State, Is.EqualTo(DuelState.DuelStarted));
            Assert.That(requester.CurrentMap, Is.SameAs(map));
            Assert.That(opponent.CurrentMap, Is.SameAs(map));
            Assert.That(requester.IsDuelOpponent(opponent), Is.True);
            Assert.That(requester.Money, Is.EqualTo(StartMoney - Fee));
            Assert.That(opponent.Money, Is.EqualTo(StartMoney - Fee));
            Assert.That((gate.Map, gate.X1, gate.Y1, gate.X2, gate.Y2), Is.EqualTo((map!.Definition, (byte)120, (byte)130, (byte)120, (byte)130)));
            Assert.That(room.IsOpen, Is.False, "There are no stands to warp to");
        });

        await room.CancelDuelAsync().ConfigureAwait(false);
        await Task.Delay(500).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(requester.DuelRoom, Is.Null);
            Assert.That(requester.CurrentMap, Is.SameAs(map), "Nobody is moved after a duel in place");
            Assert.That(requester.Position, Is.EqualTo(new Pathfinding.Point(120, 130)));
        });
    }

    /// <summary>
    /// With the arena, both players are moved to their gates. They don't pay as long as the duel doesn't start.
    /// </summary>
    [Test]
    public async Task DuelInTheArenaAsync()
    {
        var (requester, opponent) = await CreateDuelistsAsync(arenaPlugIn: true, isArenaMapActive: true).ConfigureAwait(false);

        var room = await StartDuelAsync(requester, opponent).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(room.IsInPlace, Is.False);
            Assert.That(requester.SelectedCharacter!.CurrentMap, Is.SameAs(room.Area.FirstPlayerGate!.Map));
            Assert.That(opponent.SelectedCharacter!.CurrentMap, Is.SameAs(room.Area.SecondPlayerGate!.Map));
            Assert.That(requester.Money, Is.EqualTo(StartMoney));
        });
        await room.CancelDuelAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// The opponent scores with a kill. When somebody or something else kills a player, the duel in place ends.
    /// </summary>
    [Test]
    public async Task OnlyTheOpponentScoresInPlaceAsync()
    {
        var (requester, opponent) = await CreateDuelistsAsync(false, true).ConfigureAwait(false);
        var room = await StartDuelAsync(requester, opponent).ConfigureAwait(false);
        await Task.Delay(Countdown).ConfigureAwait(false);
        var score = new UpdateDuelScorePlugIn();

        await score.AttackableGotKilledAsync(opponent, requester).ConfigureAwait(false);
        Assert.That((room.ScoreRequester, room.ScoreOpponent, room.State), Is.EqualTo(((byte)1, (byte)0, DuelState.DuelStarted)));

        var outsider = await PlayerTestHelper.CreatePlayerAsync(requester.GameContext).ConfigureAwait(false);
        await score.AttackableGotKilledAsync(requester, outsider).ConfigureAwait(false);
        await Task.Delay(500).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(room.ScoreOpponent, Is.Zero);
            Assert.That(room.State, Is.EqualTo(DuelState.DuelCancelled));
            Assert.That(opponent.DuelRoom, Is.Null);
        });
    }

    /// <summary>
    /// When the maximum score is reached, the duel ends, and the players stay where they are.
    /// </summary>
    [Test]
    public async Task PlayersStayAfterTheLastPointInPlaceAsync()
    {
        var (requester, opponent) = await CreateDuelistsAsync(false, true).ConfigureAwait(false);
        var map = requester.CurrentMap;
        var room = await StartDuelAsync(requester, opponent).ConfigureAwait(false);
        await Task.Delay(Countdown).ConfigureAwait(false);

        room.ScoreRequester = 9;
        await new UpdateDuelScorePlugIn().AttackableGotKilledAsync(opponent, requester).ConfigureAwait(false);
        Assert.That(room.State, Is.EqualTo(DuelState.DuelFinished));
        var args = new SpawnGateSelectionArgs();
        await new DuelSpawnGatePlugIn().SelectSpawnGateAsync(opponent, args).ConfigureAwait(false);
        Assert.That(args.Gate?.Map, Is.SameAs(map!.Definition), "The last killed player respawns at the spot, too");

        await Task.Delay(TimeSpan.FromSeconds(13)).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(requester.DuelRoom, Is.Null);
            Assert.That(opponent.DuelRoom, Is.Null);
            Assert.That(requester.CurrentMap, Is.SameAs(map));
            Assert.That(opponent.CurrentMap, Is.SameAs(map));
        });
    }

    /// <summary>
    /// The kill of the opponent is no player kill, but the one of an uninvolved player is.
    /// </summary>
    [Test]
    public async Task KillingOthersDuringADuelMakesAPlayerKillerAsync()
    {
        var (requester, opponent) = await CreateDuelistsAsync(false, true).ConfigureAwait(false);
        var room = await StartDuelAsync(requester, opponent).ConfigureAwait(false);
        await Task.Delay(Countdown).ConfigureAwait(false);
        Assert.That(room.State, Is.EqualTo(DuelState.DuelStarted));
        var outsider = await PlayerTestHelper.CreatePlayerAsync(requester.GameContext).ConfigureAwait(false);
        foreach (var player in new[] { requester, opponent, outsider })
        {
            player.SelectedCharacter!.State = HeroState.Normal;
        }

        await requester.AfterKilledPlayerAsync(opponent).ConfigureAwait(false);
        Assert.That(requester.SelectedCharacter!.State, Is.EqualTo(HeroState.Normal));

        await requester.AfterKilledPlayerAsync(outsider).ConfigureAwait(false);
        Assert.That(requester.SelectedCharacter!.State, Is.GreaterThan(HeroState.Normal));
        await room.CancelDuelAsync().ConfigureAwait(false);
    }

    private static async ValueTask<(Player Requester, Player Opponent)> CreateDuelistsAsync(bool arenaPlugIn, bool isArenaMapActive)
    {
        var requester = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var context = (GameContext)requester.GameContext;
        context.Configuration.Maps.First().IsActive = true;
        context.Configuration.MaximumInventoryMoney = int.MaxValue;
        var arena = new BasicModel.GameMapDefinition { Number = 64, IsActive = isArenaMapActive, TerrainData = new byte[ushort.MaxValue + 3] };
        context.Configuration.Maps.Add(arena);
        var duels = new BasicModel.DuelConfiguration { EntranceFee = Fee, MaximumScore = 10, MaximumSpectatorsPerDuelRoom = 10 };
        duels.DuelAreas.Add(new BasicModel.DuelArea
        {
            FirstPlayerGate = new BasicModel.ExitGate { Map = arena, X1 = 10, Y1 = 10, X2 = 10, Y2 = 10 },
            SecondPlayerGate = new BasicModel.ExitGate { Map = arena, X1 = 20, Y1 = 20, X2 = 20, Y2 = 20 },
            SpectatorsGate = new BasicModel.ExitGate { Map = arena, X1 = 30, Y1 = 30, X2 = 30, Y2 = 30 },
        });
        context.Configuration.DuelConfiguration = duels;
        context.DuelRoomManager = new DuelRoomManager(duels);
        if (arenaPlugIn)
        {
            // Like an admin who switches it on in the panel, while the server runs.
            context.PlugInManager.RegisterPlugIn<IFeaturePlugIn, DuelArenaFeaturePlugIn>();
            context.PlugInManager.DeactivatePlugIn(typeof(DuelArenaFeaturePlugIn).GUID);
            context.PlugInManager.ActivatePlugIn(typeof(DuelArenaFeaturePlugIn).GUID);
            Assert.That(context.FeaturePlugIns.GetPlugIn<DuelArenaFeaturePlugIn>(), Is.Not.Null);
        }

        var opponent = await PlayerTestHelper.CreatePlayerAsync(context).ConfigureAwait(false);
        requester.TryAddMoney(StartMoney - requester.Money);
        opponent.TryAddMoney(StartMoney - opponent.Money);
        return (requester, opponent);
    }

    private static async ValueTask<DuelRoom> StartDuelAsync(Player requester, Player opponent)
    {
        var actions = new DuelActions();
        await actions.HandleDuelRequestAsync(requester, opponent).ConfigureAwait(false);
        var room = requester.DuelRoom;
        Assert.That(room, Is.Not.Null, $"State {requester.PlayerState.CurrentState}, money {requester.Money}");
        await actions.HandleDuelResponseAsync(opponent, requester, true).ConfigureAwait(false);
        return room!;
    }
}
