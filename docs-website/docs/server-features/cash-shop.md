---
title: Cash shop
sidebar_label: Cash shop
sidebar_position: 4
description: The in-game cash shop of the Season 6 client, in which players spend WCoin and Goblin Points, also on a Season 2 server.
---

# Cash shop

The cash shop (in-game shop, key `X`) of the Season 6 client offers items for
**WCoin (C)**, **WCoin (P)** and **Goblin Points**. Every account has its own
balance of these three coins, and a storage which holds the bought and the
gifted items until the player uses them.

:::note
Not implemented yet: the event item list.
:::

## Settings

The plugin **Cash shop** on the [Plugins](../admin-panel/plugins.md) page switches
the cash shop on and off — while it's deactivated, the shop can't be opened — and
holds its settings:

| Setting | Default | Meaning |
|---|---|---|
| Is Gifting Enabled | yes | Players can send packages as gift. |
| Can Gift To Own Account | yes | Players can send gifts to the characters of their own account. |
| Maximum Storage Items | 0 | Maximum number of items in the storage of an account, including gifts; 0 means unlimited. A purchase or gift which doesn't fit is refused. |
| Script Language | en | The language of the [exported client script](#exporting-the-client-script), e.g. `pt-BR`: the packages' names are exported in it, if they have a translation. |
| Script Categories | – | The categories of the exported client script, each with its name and the numbers of its packages, in the order the client shows them. |
| Script Descriptions | – | The description of each package in the exported client script; `#` starts a new line. |

## Opening the shop

A player can open the cash shop when the character stands in a safezone, and
doesn't trade or talk to an npc at the same time.

## Coins

The balances are properties of the account. Coins are given by grants, which a
payment provider or a website creates through the
[web API](../admin-panel/authentication.md#granting-cash-shop-coins). The game
server applies a grant the next time the player opens the cash shop.

The plugin **Goblin Points for play time** (deactivated by default) gives players
Goblin Points each time they played for a configured interval. It's configured on
the Plugins page: the interval (default 1 hour), the points (default 10), the
minimum character level, and whether characters which level offline get them,
too.

## Product catalog

The game client doesn't get the products from the server. It loads them from
script files in its `Data\InGameShopScript` folder, and the banner from
`Data\InGameShopBanner`. The server only tells the client which version of the
script and banner to load, when the character enters the game.

The server needs its own copy of the catalog, because it decides about the
prices and the items which a player gets. It's part of the game configuration
as *Cash Shop Configuration*:

* the script version (sale zone, year and id within the year) and the banner
  version, which the server sends to the client;
* the packages, with the coin type, the price and whether they're for sale or
  can be sent as gift;
* the products of each package — either price options of which the player buys
  one, or the contents of a bundle — with the item, its level, the quantity and
  the duration.

The packages and products are identified by the sequence numbers of the client
script. If you change the catalog, change the script files of your clients the
same way, and give them a new version.

A new Season 6 database contains the catalog of the script `512.2012.084`,
which comes with the game client. Existing databases get it with the optional
configuration update *Add cash shop*. A Season 2 database has
[its own catalog](#season-2).

Some packages can't be sold, and the server refuses them even if they're marked
for sale:

* packages with items which aren't defined in the game configuration — most
  special cash shop items, like talismans;
* packages with time-limited items which can't expire, for example a time-limited
  jewel; time-limited pets, rings, necklaces and wings are sold, see
  [time-limited items](#time-limited-items), and so are time-limited
  [buff items](#buff-items) like seals for 7 days, whose buff lasts that long.
  The Season 6 catalog has these buff item packages, but not for sale; an
  administrator can put them on sale in the catalog;
* packages with a [special item](#special-items) whose plugin is deactivated.

### Editing the catalog

**Game configuration → Cash shop** in the admin panel (administrators only)
edits the catalog:

* The list shows every package with its coin type, price and flags. The column
  *Sellable* shows whether a player can buy it, or why not: a product without
  item, a time-limited product whose item can't expire (and is no buff item or
  special item), no products, or a number used twice.
* **Edit** opens a package: number, name, coin type, bundle price, the flags,
  and its products with their numbers, price, item, item level, quantity and
  duration.

Changes take effect when you save. The page doesn't change what the game client
shows: a package you put on sale must exist in the client script, and a changed
price is charged, but the client still shows the price of its script — until you
export the script and ship it with the client.

### Exporting the client script

**Export client script**, under the list of packages, downloads the cash shop
script of the game client made from the saved catalog: a zip with the folder of
the script version (for example `512.2026.001`) and its `IBSCategory.txt`,
`IBSPackage.txt` and `IBSProduct.txt`. Unzip it into the client's
`Data\InGameShopScript` folder and ship it with the client.

* Every coin with a package for sale becomes a tab (sales zone) of the shop. Its
  categories are the *Script Categories* of the cash shop plugin; packages which
  are in no category are listed in one called *Other*.
* The packages for sale are exported with their name (in the *Script Language*),
  the description of *Script Descriptions*, the price options with their
  quantity and duration, the coin and whether they can be gifted. The price
  options are ordered by price, and the buy dialog of the client lists them with
  their quantity, duration and price. If a package has several price options,
  each product is named after its quantity and duration, for example
  `Lucky Coin x10` or `Seal of Wealth (7 dias)`, so the storage shows which one
  was bought.
* The products of the packages which aren't for sale are exported, too, without
  their package, so that the items which were bought before and still wait in a
  storage keep their names.
* The item of a package or product is written as its item code, followed by
  `+level` when the product creates the item with a level (`7179+8` is Box of
  Kundun +1, a Box of Luck +8). The open source client shows the picture of the
  item at that level; clients which read only the number still get the item.
* Change the script version (and save) before you export a changed catalog: a
  client loads a script it already has under that version.

So the shop is edited in one place: change the packages here and the categories
and descriptions on the Plugins page, save, export, and ship the files with the
client.

### Season 2

A Season 2 database sells, for **WCoin (C)**, its own catalog of the client
script `512.2026.001`, which the open source client of the server ships:

| Category | Package | Price options |
|---|---|---|
| VIP | VIP | 3 days for 150, 7 days for 300, 30 days for 1000, 90 days for 2500 |
| Roleta | Lucky Coin | 1 for 10, 10 for 90, 50 for 400 |
| Selos | Seal of Ascension, Seal of Wealth, Seal of Healing, Seal of Divinity, Seal of Sustenance | each 1 day for 30, 7 days for 150, 30 days for 500 |
| Kundun | Box of Kundun +1 to +5 | 100, 200, 400, 600 and 800 |

The player chooses the price option (the number of coins, or the duration) in
the buy dialog. The VIP package is a [VIP pass](#special-items), the Lucky Coin
is the coin of the roulette (`/roleta`), and a seal applies its buff directly
when it's used from the storage, for the chosen duration (see
[buff items](#buff-items)). The prices are for testing: an administrator changes
them in **Game configuration → Cash shop** (the price of each price option), then
exports the client script and ships it with the client, so that the client shows
the new prices. The names, categories and descriptions of the exported script
are in Portuguese. Existing Season 2 databases get the catalog, and the
activated cash shop, with the configuration update *Add Season 2 cash shop*; a
catalog of another client script, like the one of the Season 6 client, is
replaced by it.

The mandatory configuration update *Update Season 2: durations in the cash shop*
gives existing Season 2 databases the durations of the VIP pass and the seals,
and overwrites their prices; the other packages stay as they are. The first
catalog sold the VIP pass for 7 and 30 days in two packages and the seals for
30 minutes: the VIP pass for 30 days of the second package isn't for sale
anymore, but the ones in the storages can still be used, and the seals of
30 minutes in the storages become seals of 1 day.

## Buying

A purchase takes the price from the coin balance of the package's coin type and
adds the products to the storage of the account. A bundle package adds all of
its products for the price of the package; the other packages are price options
(for example 1, 3, 7 or 30 days) of which the player buys one.

## Gifts

A player can buy a package as gift for any character, also of an offline player.
The sender pays, and the products go to the gift storage of the recipient's
account, together with the name of the sender and the message. Only packages
which are marked as giftable can be sent; in the catalog of the game client
these are the Goblin Point packages and some WCoin (P) packages.

## Using items

A bought or gifted item waits in the storage of the account until the player
uses it with any character of the account. Using it puts its items into the
inventory, with the item level and quantity of the product. If the inventory
doesn't have space for all of them, nothing is added and the item stays in the
storage.

### Time-limited items

Many products are sold for a limited time, for example a pet for 1, 7 or 30
days. The time starts when the player uses the product from the storage, not
when it's bought, so a gift or purchase can wait in the storage. The tooltip of
the item shows the time left. Buying the same product again gives another item.

While it's valid, a time-limited item works like any other one. It stays in the
inventory of its owner: it can be moved within the inventory and equipped, but
not stored in the vault, traded, offered in a personal store, used in a crafting
window, dropped, sold or repaired, and it doesn't wear out with time.

When it expires, the player gets a message. The item stays in the inventory,
shown as expired, and has no effect anymore, also if it's equipped. It can't be
equipped again. The player gets rid of it by selling it to an NPC, which pays
the small amount the client shows (for example 1000 zen for a Pet Panda), or by
dropping it, as far as the item allows it.

Only items which are worn can be time-limited, and only if they can be dropped
or sold once they expired; otherwise they would stay in the inventory forever.
The server doesn't sell other time-limited products, and the catalog editor
shows why.

The plugin *Expiration of time-limited items* checks for expired items every
minute (*Check Interval* in its configuration). Existing databases get the rules
and prices of the rented items, and their packages on sale, with the mandatory
configuration update *Sell the rented items of the cash shop*.

### Gold and Silver Keys

The Gold Key and the Silver Key open a Sealed Golden Box and a Sealed Silver
Box. Put a key together with its sealed box into the chaos machine of the
chaos goblin; the combination always succeeds, costs no money and creates a
Golden Box or a Silver Box. Like a *Box of Luck*, an opened box is used by
dropping it: it gives an excellent item, a jewel, or money otherwise. The
Golden Box has the better contents. Their drop groups can be changed on the
**Item drops** page (*Item box drops*).

The sealed boxes don't drop from monsters by default, because their original
source and chances aren't known. Add them to a drop group to make the keys
useful. Existing databases get the keys and boxes with the configuration update
*Add golden and silver boxes*.

### Reset fruits

The reset fruits of strength, agility, vitality, energy and command (the last
one only for Dark Lords) take back invested points of their stat and return them
as level up points. Each durability of a fruit takes back 10 points, and a
bought fruit has a durability of 100, like in the game client, so it takes back
up to 1000 points, but never below the base value of the character class. The
fruit is used up, even if fewer points were invested. All items have to be
unequipped, and the points don't count towards the maximum of the usual fruits
which remove points. The fruits can't be traded, dropped or sold.

Existing databases get the fruits with the optional configuration update *Add
reset fruits*, which also puts their packages on sale. Each fruit is handled by its own plugin, for example *Reset Fruit of
Strength Consume Handler*, which can be deactivated on the **Plugins** page. Its
configuration there also sets the *Points per durability* (10 by default).

### Elite potions

The elite potions recover a percentage of the maximum value immediately,
independent of the character level, as the game client describes them:

| Potion | Recovers |
|---|---|
| Elite Healing Potion | 100% health |
| Elite Mana Potion | 100% mana |
| Medium Elite Healing Potion | 65% health |
| Elite SD Potion | 65% shield |

They share the cooldown of the usual potions, stack up to 50 pieces, and can't
be traded, dropped or sold. The percentage and the cooldown can be changed in
the configuration of their consume handler plugins, for example *Elite Healing
Potion Consume Handler*, on the **Plugins** page.

Existing databases get the potions with the configuration update *Add elite
potions*.

### Rings and necklaces

The rings and necklaces of the shop are defined as items with fixed bonuses,
like the game client shows them. They can't be upgraded, traded, dropped or
repaired. A permanent one can be sold to an NPC, for example to get rid of one
which wore out.

| Item | Bonus |
|---|---|
| Lethal Wizard's Ring | damage +15%, wizardry damage +15%, attack speed +10 |
| Sapphire Ring | automatic HP recovery 3%, maximum mana +4% |
| Ruby Ring | automatic HP recovery 3%, maximum HP +4% |
| Topaz Ring | automatic HP recovery 3%, zen from monsters +30% |
| Amethyst Ring | automatic HP recovery 3%, damage decrease 4% |
| Ruby Necklace | automatic HP recovery 3%, excellent damage rate +10% |
| Emerald Necklace | automatic HP recovery 3%, attack speed +7 |
| Sapphire Necklace | automatic HP recovery 3%, mana after hunting monsters +mana/8 |

The shop sells them for a limited time (see
[time-limited items](#time-limited-items)); once expired, they can be sold to an
NPC for 1000 zen. Existing databases get them with the configuration update *Add
cash shop rings and necklaces*.

### Crafting talismans

The **Talisman of Luck** and the **Talisman of Chaos Assembly** are put into the
chaos machine together with the items of a crafting:

* The Talisman of Luck increases the success rate by its durability in percent
  (1, 5 or 10, depending on the bought product). Several talismans can be put
  in, up to a total durability of 10, and the rate never exceeds the maximum
  rate of the crafting. It's accepted by the +10 to +15 item upgrades, the
  fruits, the wings, capes and 3rd wings, the Fenrir stages, the shield potions,
  and the Dark Horse and Dark Raven of the pet trainer. The craftings of the
  event tickets and the Fenrir upgrade don't accept it yet.
* The Talisman of Chaos Assembly keeps the item of a +10 to +15 item upgrade
  when the upgrade fails. Only one can be put in.

Both are used up by the crafting, whether it succeeds or fails. In the admin
panel, they are optional required items of the craftings: the Talisman of Luck
adds its percentage per durability (*Add Percentage*), and the Talisman of Chaos
Assembly has the fail result *Disappear And Protect Referenced Items*. Existing
databases get them with the configuration update *Add crafting talismans*.

### Special items

Some items aren't put into the inventory. A plugin applies them when the player
uses them from the storage, and each of them can be deactivated and configured
on the **Plugins** page:

| Plugin | Item | Effect |
|---|---|---|
| Cash shop: Vault Expansion Certificate | Vault Expansion Certificate | extends the vault of the account |
| Cash shop: Magic Backpack | Magic Backpack | adds an inventory extension to the character, up to *Maximum Extensions* (at most 4) |
| Cash shop: Summoner Character Card | Summoner Character Card | lets the account create Summoners |
| Cash shop: Rage Fighter Character Card | Rage Fighter Character Card | lets the account create Rage Fighters |
| Cash shop: VIP pass | VIP Pass (the client's 30-Day Pass) | grants the VIP status to the account for the duration of the product in whole days (times its quantity), or extends it (like `/setvip`); a product without duration grants as many days as its quantity |

An item can't be used when its effect is already applied, for example when the
vault is already extended; it stays in the storage then. A new inventory
extension can be used after selecting the character again.

The plugin *UnlockSummonerAtLevel1* unlocks the Summoner for every account,
which makes the Summoner Character Card useless. Deactivate that plugin if you
sell the card.

While the plugin of a special item is deactivated, its packages can't be bought,
and bought items stay in the storage until the plugin is active again.

### Talisman of Resurrection

When a character dies while it carries a Talisman of Resurrection in its
inventory, it's respawned at the place of its death instead of the safezone, and
one talisman is used up. It doesn't apply in mini games, duels and guild wars,
which have their own spawn places. The plugin *Talisman of Resurrection* can be
deactivated on the **Plugins** page.

The item exists in a new Season 6 database. Existing databases get it with the
optional configuration update *Add the Talisman of Resurrection*, which also
puts its packages on sale.

### Talisman of Mobility

The Talisman of Mobility can be used twice. The first use saves the place of
the character, the second one warps the character back to it and uses the
talisman up. The place is kept when the character leaves the game; saving
another place replaces it. The talisman can't be used in mini games or on
configured duel maps, including spectator areas. It can't return a character
to a duel map.
If the character doesn't fulfill the requirements of the saved map anymore,
e.g. it saved a place in Icarus and lost its wings, it gets a message and
keeps the talisman and the saved place. The same applies while the saved map
is deactivated or unavailable; the return can be retried when it is available again.
A half-used talisman cannot be put in the account vault because the saved place
belongs to the character that used it.
The plugin *Talisman of Mobility Consume Handler* can be deactivated on the
**Plugins** page.

The item exists in a new Season 6 database. Existing databases get it with the
optional configuration update *Add the Talisman of Mobility*, which also puts
its packages on sale.

### Invitation to Santa Village

The Invitation to Santa Village can be used ten times. Each use warps the
player to the safezone of the Santa Village. It isn't used up when the player
is already there, or when the map is deactivated. The target map can be changed
in the configuration of the plugin *Invitation to Santa Village Consume
Handler* on the **Plugins** page.

### Lucky item tickets

The ten lucky item tickets (1st and 2nd Lucky Armor, Pants, Helm, Gloves and
Boots Ticket) are put into the inventory like other items. The player exchanges
a ticket at David in Elveland, in the *Exchange Lucky Item* window: he gives the
lucky armor of the ticket's tier and kind which the character class can wear.
The 1st tickets give the Scale, Silk, Sphinx and Violent Wind sets (level 1),
the 2nd tickets the Adamantine, Dragon, Guardian, Legendary, Red Wing, Atlans
and Storm Jahad sets (level 150). When more than one set fits the class, the
one made for the fewest classes is given, for example the Atlans Armor for a
Magic Gladiator. A ticket without an armor for the class, like a helm ticket for
a Magic Gladiator, isn't accepted.

Lucky armors can't be traded, dropped, stored, sold in a personal store,
repaired or upgraded with jewels. The exchange is configured as the crafting
*Lucky Item Exchange* of David. Existing databases get the items, the exchange
and the ticket packages with the configuration update *Add lucky items*. The
refinery window of David, and the Jewel of Extension and Jewel of Elevation,
don't have a function yet.

### Buff items

Seals, scrolls, elixirs and auras give a buff for a limited time. Like in the
original game, using one from the cash shop storage applies its buff directly;
it never goes into the inventory. The buff lasts for the duration of the product,
for example 7 days, or, for a product without duration, as long as in the table
below, times the quantity. A buff item which is in the inventory anyway (for
example a seal which an older server delivered there) is used with a right
click: it's consumed and gives its buff for the duration of the table. The
values, durations and buff icons are the ones which the game client shows for
these items:

| Item | Effect | Duration |
|---|---|---|
| Seal of Ascension | experience ×1.5 | 30 minutes |
| Seal of Wealth | experience ×2, item drop rate ×1.5 | 30 minutes |
| Seal of Sustenance | no experience (also no master or bonus experience) | 30 minutes |
| Seal of Healing | experience ×1.5, automatic life recovery +5% | 30 minutes |
| Seal of Divinity | item drop rate ×1.5, automatic mana recovery +5% | 30 minutes |
| Master Seal of Ascension | master experience ×1.5 | 30 minutes |
| Master Seal of Wealth | master experience ×2, item drop rate ×1.5 | 30 minutes |
| Seal of Wealth (13/116) | item drop rate ×1.5 | 30 minutes |
| Gladiator's Honor | experience +20% in Vulcanus | 30 minutes |
| Max AG Boost Aura | maximum AG + character level | 30 minutes |
| Max SD Boost Aura | maximum SD + character level × 10 | 30 minutes |
| Scroll of Quickness | attack speed +15 | 30 minutes |
| Scroll of Defense | defense +60 | 30 minutes |
| Scroll of Wrath | physical damage +30 | 30 minutes |
| Scroll of Wizardry | wizardry damage +30 | 30 minutes |
| Scroll of Health | maximum life +200 | 30 minutes |
| Scroll of Mana | maximum mana +300 | 30 minutes |
| Scroll of Battle | critical damage chance +20% | 30 minutes |
| Scroll of Strength | excellent damage chance +20% | 30 minutes |
| Scroll of Healing | automatic life recovery +3%, maximum life +100 | 30 minutes |
| Elixir of Strength, Agility, Health, Energy, Control | the stat +50 | 10 days |

Only one seal of experience (Ascension, Wealth, Sustenance, Healing and the
master seals) and one elixir is active at the same time; using another one
replaces it, also when the active one has more time left, and the game client
warns about it before it uses an item of the storage. Using the same seal again
replaces it, too: the new duration starts, the remaining time of the old one is
not added. The same applies to the Scrolls of Battle and Strength. The Seal of
Sustenance also blocks the bonus experience of pets and rings. The buffs of
seals, elixirs and auras stay when the character dies, the buffs of scrolls end.

The character keeps its buffs when it leaves the game, and gets them back with
the time they have left when it enters the world again. The time also runs while
the character is offline, like the period items of the original game: a seal of
7 days ends 7 days after it was used. The game client shows the buff icon with
the time left.

The item drop rate raises the chances of the drop item groups of a killed
monster which drop items, for the player who killed it. The chance of money
drops stays the same. Existing databases get the item drop rate with the
configuration update *Add the item drop rate of seals*, which also adds the
second Seal of Wealth (13/116). It isn't sold in the in-game shop.

The Gladiator's Honor can only be used in Vulcanus, and its experience bonus
only counts there. The game client doesn't tell its duration, so it lasts as
long as a seal. The map is set in the configuration of the plugins "Gladiator's
Honor consume handler" and "Vulcanus experience bonus". Its higher drop rate
of rare items isn't implemented yet.

:::note
Not implemented yet: the Seal of Mobility and the Party EXP Scroll.
:::

Two talismans give a protection instead of a stat. Like the seals, their buffs
last 30 minutes and stay when the character dies:

| Item | Effect |
|---|---|
| Talisman of Guardian | no loss of experience or zen when a monster kills the character |
| Talisman of Item Protection | the equipped items don't lose durability, except the pet |

The client's shop script has no products for them. Existing databases get them
with the configuration update *Add the protection talismans*.

The items and their packages exist in a new Season 6 database. Existing
databases get the items with the configuration update *Add buff items*. Their
packages in the cash shop are time-limited, and a time-limited consumable isn't
supported yet, so they can't be sold. An administrator can still give the items
to players, for example in a merchant store.

### Kalima Ticket

The Kalima Ticket can be used ten times. A right click outside of the safezone
opens a gate to Kalima for the player and its party, like a Lost Map. The level
of Kalima is the highest one whose minimum character level the character
reached. The minimum levels are the ones the game client shows: 40, 131, 181,
231, 281, 331 and 350, and 20, 111, 161, 211, 261, 311 and 350 for Magic
Gladiators, Dark Lords and Rage Fighters. They can be changed in the
configuration of the plugin *Kalima Ticket Consume Handler* on the **Plugins**
page. The ticket isn't used up when no gate can be opened.

The optional update *Add kalima ticket* adds the ticket to an existing
configuration and puts its packages on sale. Deselect it to keep them off sale.
