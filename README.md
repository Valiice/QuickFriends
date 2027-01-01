# QuickFriends

[![GitHub Downloads (all assets, all releases)](https://img.shields.io/github/downloads/Valiice/QuickFriends/total?style=flat-square&color=blue)](https://github.com/Valiice/QuickFriends/releases)
[![GitHub Release](https://img.shields.io/github/v/release/Valiice/QuickFriends?include_prereleases&style=flat-square&color=green)](https://github.com/Valiice/QuickFriends/releases/latest)
[![GitHub License](https://img.shields.io/github/license/Valiice/QuickFriends?style=flat-square&color=orange)](LICENSE.md)
[![GitHub Issues](https://img.shields.io/github/issues/Valiice/QuickFriends?style=flat-square)](https://github.com/Valiice/QuickFriends/issues)
[![Discord](https://img.shields.io/badge/Discord-Join-5865F2?style=flat-square&logo=discord&logoColor=white)](https://discord.gg/bvsj3ZDWpF)

A faster friend list for FFXIV, with your party, player search and online status in the same window.

The game loads your friends ten at a time, and for friends on other worlds you have to refresh them one by one to see if they are online. QuickFriends loads everyone at once and looks up the unknown ones for you.

**QuickFriends is in beta.** It works, but not every part has been tested by many people yet. If something looks wrong, please tell me on [Discord](https://discord.gg/bvsj3ZDWpF).

## Installation

1. Add my custom plugin repository: [https://raw.githubusercontent.com/Valiice/DalamudPluginRepo/master/repo.json](https://github.com/Valiice/DalamudPluginRepo)
2. Search for **QuickFriends** in the Plugin Installer.
3. Install and Enable.

Not on the official repo. Alternatively, build with `dotnet build QuickFriends/QuickFriends.csproj -c Release` and load `QuickFriends/bin/Release/QuickFriends` as a dev plugin.

## Getting started

Open your friend list like you always do and QuickFriends opens in its place. `/quickfriends` works too.

The key you already use for the game's Social window (O unless you changed it) opens QuickFriends too, and pressing it again closes it. If you would rather keep the game's own windows, turn that off in the settings.

## Friends

- **Find someone** by typing part of their name or your note. You can also filter by group and sort by name, world, location, job and more.
- **See where they are.** Friends on your world show their location. Friends online on another world show the violet flower and the world name.
- **See when offline friends were last online,** as far as QuickFriends saw it itself. It sees them when the list loads, when it checks them, when they send you a tell, and when a friend in your Free Company logs in or out. Hover it for the exact time.
- **Everyone is checked every 30 minutes**, unless you turn it off in the settings. This also works with the window closed and makes the last seen times more accurate. It waits while you are in a duty or a cutscene.
- **Groups first** puts the friends in your groups at the top. They are also the first ones QuickFriends checks.
- **Old names.** If you also use PlayerTrack, hover a name to see what they used to be called. Searching an old name works too.
- **"Status unknown"** means the game has not been told yet. QuickFriends asks the server about these friends when you open the list, one every 3 seconds. The first time after you log in, the game does it itself, ten every 10 seconds. A friend on another world who sends you a tell, or whom a plugin like GoodFriend names in chat, is checked too, right away if QuickFriends is open and otherwise when you open it.
- **Check one friend** with the round arrow at the end of their row. **Check other worlds** at the bottom checks everyone who is not on your world, ten every 10 seconds. Friends who do not answer are asked again one by one.
- **Click a friend** to write a note, pick a name color or open their Lodestone page.
- **Friend requests** are always at the top. Click one to accept or decline it.
- **Right click a friend** for the game's own menu, with the same entries your other plugins add there.
- **The buttons on a row** teleport to their estate, invite them, start a tell, or open their adventurer plate or search info. You only see the ones that work for that friend. Search info, for example, only works on your own world, and the Party Finder button only shows while they are recruiting.

## Party

See everyone's job, level, location and company, and your party bonus. You can reorder and sort the party, make someone leader, kick, leave, disband, or turn a cross-world party into an in-world one. The game still asks you to confirm.

## Search

Find players on your current world by name, job, level, location, status, company or language. Leave a field alone to include everyone. The game returns up to 200 players and does not allow searching inside a duty.

## Your search info

The top of the window shows your own online status, languages and search comment, and you can change them there. Your comment is only sent when you press Save. Inside a duty you can only change your status.

## Settings

The cog opens the settings. Double click the top of the window to minimize it.

| Setting | Default | Does |
|---------|---------|------|
| Send more requests than the game does | On | Loads the whole list at once and checks friends on other worlds for you. Off keeps to what the game itself does, and also turns off the next setting and the Check other worlds button. The list still loads again after a cross-world duty and when a friend request changes, and every 30 minutes unless you turn that off too. |
| Look up friends with an unknown status | On | Asks the server about them when you open the list. |
| Open instead of the game's Social window | On | Off opens the game's own windows. `/quickfriends` still opens this one. |
| Show when offline friends were last seen | On | Remembers when QuickFriends last saw each friend online. |
| Check friends every 30 minutes, also when closed | On | Loads the list and checks other worlds in the background, so last seen times are more accurate. Without extra requests it only loads the list. |
| Show colors and notes in the game's friend list | On | Your notes and name colors show there too. |
| Show Support and Discord buttons | On | The two buttons at the top of the window. |
| Debug trace | Off | Writes a log for troubleshooting. |
| Friend list key | None | An extra key that opens your friend list. |

You can also import name colors from Simple Tweaks.

## Good to know

- Loading everything at once and looking up friends sends more requests than the normal game does. One setting turns all of that off. You can still check one friend at a time with the refresh button on their row.
- Lookups stop when you close the window, unless the check every 30 minutes is on. With everything closed, the plugin only does its check every 30 minutes. Turn that off and it asks the server for nothing.
- Notes, colors and last seen times stay on your computer.
- To add, remove or group friends, use the address book button. It opens the game's own list.
- After a game update, some parts wait until I have checked them against the new version: fast loading, lookups, the right click menu, answering friend requests, and notes and colors in the game's list. The window itself keeps working.

## Help and support

Questions, bug reports and ideas are welcome on Discord: [join Vali's Plugins](https://discord.gg/bvsj3ZDWpF).

The plugin is free and stays free. If you want to say thanks, you can [buy me a coffee on Ko-fi](https://ko-fi.com/valiice). A donation is only a thank-you and buys nothing extra.

## License

Copyright © 2026 Valiice

QuickFriends is licensed under the GNU Affero General Public License v3.0. See [LICENSE](LICENSE.md) for details.
