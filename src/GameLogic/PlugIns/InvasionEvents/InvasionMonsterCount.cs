// <copyright file="InvasionMonsterCount.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// The monsters of one kind which an invasion spawned on one map.
/// </summary>
/// <param name="MapNumber">The number of the map.</param>
/// <param name="MonsterNumber">The number of the monster definition.</param>
/// <param name="Alive">How many of them are alive.</param>
/// <param name="Total">How many of them were spawned.</param>
public record InvasionMonsterCount(ushort MapNumber, short MonsterNumber, int Alive, int Total);
