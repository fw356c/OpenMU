// <copyright file="DamageRatesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.DamageRates;

/// <summary>
/// Tests the rates of the damage and the buffs (<see cref="DamageRatesConfiguration"/>).
/// </summary>
[TestFixture]
public class DamageRatesTest
{
    private const int SoulMaster = 2;
    private const int BladeKnight = 6;
    private const int MuseElf = 10;
    private const int DarkLord = 16;

    /// <summary>
    /// The damage against a player gets the general rate, the rate of the class and its rate against the class of the player.
    /// </summary>
    [Test]
    public void PvpDamageGetsTheRatesOfBothClasses()
    {
        var rates = new DamageRatesConfiguration();

        // 90% of the soul master against players, 700% against knights.
        Assert.That(rates.Apply(1000, SoulMaster, BladeKnight), Is.EqualTo(6300));

        // 100% of the blade knight, 70% against elves.
        Assert.That(rates.Apply(1000, BladeKnight, MuseElf), Is.EqualTo(700));
    }

    /// <summary>
    /// The damage against monsters gets the general rate and the rate of the class.
    /// </summary>
    [Test]
    public void PvmDamageGetsTheRateOfTheClass()
    {
        var rates = new DamageRatesConfiguration { GeneralPvmRate = 50 };

        Assert.That(rates.Apply(1000, SoulMaster, null), Is.EqualTo(600));
        Assert.That(rates.Apply(1000, DarkLord, null), Is.EqualTo(275));
    }

    /// <summary>
    /// The buffs give the other classes their rate: the greater damage gives the elf all and the knight 40%.
    /// </summary>
    [Test]
    public void BuffsGiveEachClassItsRate()
    {
        var rates = new DamageRatesConfiguration();

        Assert.That(rates.BuffRateFor(1, MuseElf), Is.EqualTo(1f));
        Assert.That(rates.BuffRateFor(1, BladeKnight), Is.EqualTo(0.4f));
        Assert.That(rates.BuffRateFor(4, BladeKnight), Is.EqualTo(0.1f));
        Assert.That(rates.BuffRateFor(99, BladeKnight), Is.EqualTo(1f));
    }

    /// <summary>
    /// A scaled element has its rate of an added value, and of what a multiplied value adds.
    /// </summary>
    [Test]
    public void ScaledElementScalesAddedAndMultipliedValues()
    {
        Assert.That(new ScaledElement(new ConstantElement(100), 0.4f).Value, Is.EqualTo(40f));
        Assert.That(new ScaledElement(new ConstantElement(1.5f, AggregateType.Multiplicate), 0.4f).Value, Is.EqualTo(1.2f).Within(0.0001f));
    }
}
