# Castle Siege mini-map and guild commands

During the battle (`Start` state), the guild master of each participating
alliance's master guild receives mini-map updates every three seconds while on
the Castle Siege map. Ordinary guild members and masters of allied member guilds
do not receive these tactical snapshots.

Updates show up to 1,000 players on the commander's own siege side, including
allied guilds, together with living castle gates and Guardian Statues. Players
on other maps and opposing sides are excluded. Updates stop when the battle
ends or the commander leaves the siege map.

The server pushes these updates automatically. The existing client protocol
has no mini-map subscription request or acknowledgment, so opening the UI does
not require a new request packet.

An alliance master can select one of seven command groups and place an attack,
defend, or wait order at a target coordinate. The server relays the selected
group and command to players on the same siege side and map, including the
commander. The group selects a numbered marker slot; it does not select a siege
side. Attempts are limited to one per second per player, including unauthorized
attempts, to keep repeated requests from flooding the siege's shared lock and
other players' connections.

The client must support the Castle Siege commander interface and the player
position (`B6`), NPC position (`BB`), and guild command (`B2:1D`) packets. Within
each update, the player packet replaces the position layer and the NPC packet
adds structures afterward. The commander position is already known locally;
the existing position packet has no separate commander-identity field.

## Player kills during the battle

During the battle, players of different siege sides may attack and kill each
other without becoming outlaws, and the attacks don't start the self-defense.
The attacking sides are enemies of each other as well as of the defenders.
This applies only on the Castle Siege map and only to players with a siege
side. Killing a player of the own side, or any player outside the battle, is
still a normal player kill.

## Gate and statue list

The list of castle gates and Guardian Statues, with their health, upgrade
levels and positions, is only answered while the Senior's window is open, and
only shows the structures to the guild master and assistant master of the
castle owner guild. Other players get an empty list.

## Friendly fire during the battle

During the battle, players of the same siege side can't damage each other,
including with area skills and pets. This applies only on the Castle Siege map
and only to players with a siege side.

## Restarting after a missed cycle end

When the server wasn't running at the end of a cycle (`EndCycle`), it notices
on the next start: if the selected guilds of a battle are still stored while
the schedule is already before the guild selection (`Notify`) of the next
cycle, the old registrations, marks and selected guilds are cleared, as the
cycle end would have done. A cycle which ended without selecting guilds leaves
no trace, so its registrations stay.

## Teleporting over gates

While a castle gate is closed, players can't use the Teleport or Teleport Ally
skill to cross it. The gate blocks a teleport when the straight line between
the start and the target passes through its area. An opened or destroyed gate
doesn't block teleports. The castle walls are ordinary terrain and are not
covered by this rule.

## Lord's Mix

The Senior offers the Lord's Mix to the guild master of the castle owner guild.
It needs 30 Jewels of Guardian, a Packed Jewel of Bless and a Packed Jewel of
Soul (30 jewels each) and 1,000,000,000 zen, and always succeeds. The result is
a random item of its list: in the Season 6 data, excellent weapons and armor
with two to four excellent options, and a few normal ones. Other players,
including the assistant master, get a message and nothing is taken.

The number of successful mixes is limited by *Lord's Mix Limit* of the castle
siege configuration (0 means no limit), per *Lord's Mix Limit Period*:

- **Day** (Season 6 data, one mix): the count starts again at midnight, server
  local time.
- **Siege Cycle:** the count is reset when a siege ends, also when the castle
  keeps its owner. A server start after the end of the siege keeps the count of
  the current cycle.

The count is kept in the database and read again for every mix, so the limit
also holds when the castle's map runs on several game servers.

The required items, the price and the possible results are those of crafting 18
of the Senior and can be changed like those of other craftings; each result item
can have its own excellent option chance. Existing Season 6 databases get the
Lord's Mix with the optional update "Lord's Mix".

## Land of Trials entry fee with coins and items

The guild master of the castle owner guild sets the entry fee of the Land of
Trials in the window of its guard (open source client): any combination of
zen, WCoin (C), WCoin (P), Goblin Points and up to four kinds of items, and
whether players outside of the owner's guild and alliance may enter at all.
The owner's guild and alliance always enter for free.

- **Zen** goes to the tribute of the castle as before, which the guild master
  withdraws at the Senior.
- **Coins** are taken from the account balances which the cash shop uses and go
  to the *coin vault* of the castle.
- **Items** are taken from the inventory and go to the *castle chest*. For a
  stackable item, each item of a stack counts; a partly used stack stays in the
  inventory with the rest. The items keep their options.

The fee is charged all or nothing: everything is checked first, and a player
who lacks a part of it pays nothing. When the castle chest has no room for the
items of a fee, nobody can enter with that fee until the guild master takes
items out; the player gets a message and pays nothing. Every change of the fee
increases its version: when a player enters with a fee which changed since his
window showed it, he's refused and his window shows the new fee. Clients
without the window (the original clients) still enter through the old guard
window and pay the complete fee, and the Senior's window still sets the zen
only.

### Castle chest

The guild master of the castle owner opens the castle chest in the dialog of the
Senior. He takes items into his inventory (as far as it has room) and coins into
his account. The chest and the coin vault belong to the castle, not to the guild:
when the castle gets a new owner, the new guild master gets them, while the fee
itself is reset like the taxes. An administrator can empty both with
*Clear castle chest* on the castle siege page of the admin panel (MCP tool
`castle_siege_clear_chest`). Every charge and withdrawal is written to the log
of the game server ("Castle hunt zone fee: ..." and "Castle chest: ...").

### Configuration

The plugin *Castle hunt zone fee* (feature plugin, active by default) is
configured on the plugin page of the admin panel:

| Setting | Default | Meaning |
|---|---|---|
| Is WCoin C / WCoin P / Goblin Points Allowed | on | which coins the owner may ask for |
| Maximum Zen | 10,000,000 | highest zen fee (the Senior's window keeps its own limit of 300,000) |
| Maximum WCoin C / WCoin P | 100 | highest coin fee |
| Maximum Goblin Points | 1,000 | highest goblin points fee |
| Chest Capacity | 120 | items which the castle chest holds (at most 256) |
| Allowed Items | Jewels of Bless, Soul, Chaos, Life and Creation, up to 10 each | items the owner may ask for, by group, number and level, with the highest quantity |

When a coin or item is no longer allowed, it isn't charged anymore, and a fee
above a lowered limit is charged with the limit. Deactivating the plugin brings
back the zen only fee; the chest can still be opened and emptied.

### Updating a server

The data of the fee and the chest is added by the database migration
`AddCastleHuntFeeAndChest`, which the server applies when it starts, and the
plugin configuration is created at the start, too. Running
`deploy/season2/install-vps.sh` again is enough; no update plugin has to be
installed. The players need the client version with the new guard window and
the castle chest.

## Crafting bonus in the chaos machine window

The success rate which a crafting window shows is calculated by the game
client, but the server adds the crafting bonus of the player to it: the bonus
of the castle owner (*Crafting Bonus Percentage* of the plugin "Castle siege
owner benefits") and the bonus of the Crywolf fortress (*Chaos Rate Benefit*
while it is in peace, when *Chaos Rate Benefit For All Mixes* is on). While the
fortress is occupied and *Is Penalty Active* is on, *Chaos Rate Penalty* of the
Crywolf plugin is subtracted instead; it is 0 by default, like in the original
game. A success rate of 0 or 100 percent is kept, any other result stays
between 1 and 100 percent.

So that the open source client shows the same success rate as the server
uses, the server sends both bonuses and their total when a crafting window is
opened and whenever one of them changes. The window then shows them
separately, for example `Chance de sucesso: 60%  +5% CS  -10% Crywolf  = 55%`.
Changes of the plugin configuration apply without a restart: at the next check
of the castle owner benefits or the next tick of the Crywolf plugin, and at the
latest when the window is opened again.
