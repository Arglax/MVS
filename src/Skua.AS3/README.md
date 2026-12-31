# Skua.AS3: patching skua.swf

`skua/bin/skua.swf` is the shipped build. `Skua.Flash.Ruffle` embeds it as `web/skua.swf`. It is ahead of the `.as` files in `skua/src`:

- The mobile features (MobileHudUI, TouchInventoryUI, ClassRatingsUI, GameMenusUI, DropsUI) were merged into `skua.module.Modules` as static members.
- The machine has no mxmlc/Flex SDK, so `compile-as3.ps1` cannot rebuild the swf.

The swf is changed with FFDec (`..\FFDec\ffdec.jar`, JPEXS 24.x) and its own AS3 compiler. Java must be on PATH.

## Procedure

1. Export the current swf's scripts:

   ```powershell
   .\Skua.AS3\patch-swf.ps1 -Mode export -Dir C:\temp\skua-exp
   ```

2. Copy only the classes you change into a separate folder, keeping the package path:

   ```
   C:\temp\skua-work\scripts\skua\module\Modules.as
   C:\temp\skua-work\scripts\skua\Externalizer.as
   ```

   Edit them there. Classes that are not in that folder stay as compiled.

3. Import. This step:
   - backs up the swf next to itself (`skua.swf.<time>.bak`);
   - recompiles the scripts into a new swf;
   - exports the new swf again, which proves FFDec loads it;
   - diffs every `addCallback` name, `external.call` name and `mvs*` key against the old swf;
   - replaces the swf only if nothing was lost.

   ```powershell
   .\Skua.AS3\patch-swf.ps1 -Mode import -Dir C:\temp\skua-work
   ```

4. Mirror the change into the reference `.as` in `skua/src` by hand:
   - `MobileHudUI.as` for options, HUD, chat, bag, quest and guild;
   - `TouchInventoryUI.as` for the touch bag;
   - `Externalizer.as` for callbacks.

   Those files document the code. Their indentation and some older parts differ from the decompiled `Modules.as`, which is the source of truth.

5. To list the names alone, run:

   ```powershell
   .\Skua.AS3\patch-swf.ps1 -Mode names
   ```

The raw FFDec commands behind the script:

```
java -jar FFDec\ffdec.jar -cli -export script <outdir> <in.swf>
java -jar FFDec\ffdec.jar -cli -onerror abort -importScript <in.swf> <out.swf> <dir>\scripts
```

Java prints `WARNING: ... restricted method` lines on stderr. They are harmless.

FFDec's compiler is lenient. A misspelled name compiles without a word and only fails at run time. Tested: `Modules.noSuchThing` imported cleanly. So before importing:

- check by hand that every function and field the edit calls exists;
- wrap new per-frame code in try/catch that records the error (`mvsNote`), so a slip cannot break the game's frame.

## Native option rows

Each MVS feature is a row in the game's own Options window:

- rows are listed in `MH_OPTS`;
- each row gets the gold MVS tag and the (?) guide;
- values are stored in `litePreference.data.dOptions[key]`;
- the page is told each value through `mvsOption("key:on|off")`.

Every key in `MVS_UI_KEYS` is forced off while the `mvsUi` master row is off. Keys in `MH_DEFAULT_OFF` are off until turned on.

| Key | Default | What it does in the swf |
| --- | --- | --- |
| `mvsOptRows` | on | Options rows 70 px (were 35) with 1.35x names, a 1.4x switch, and headers at 1.5x. Restacks the list and updates `dRun`. Keeps the drag-scroll alive when only the taller rows overflow. |
| `mvsBagUi` | on | `LPFFrameInvAQ`: search bar 32 px tall with a 16 pt font. The tab strip is scaled so the widest run of three neighboring tabs fills the search bar's width, and it is clipped to exactly that. MVS's own drag moves it at finger speed, in place of the game's TouchScroll. If the taller tabs reach y 100, the list and category strip move down and give up that height. The Q/E hints are hidden. A round red X (`mvsSearchClear`) sits at the right end of the search bar while the box has text: a tap empties it and sends the box's own `Event.CHANGE`, so the bag searches again. Row text is raised to at least 16 pt (names) and 15/13 pt (level and its label) at the bag's row height, the MVS ratings chip to 15 pt and the Sort chip to 16 pt, and the Sort menu rows to 36 px with 17 pt text. |
| `mvsChatUi` | on | Chat text 1.35x in both chat modes. The chat log always stays visible. The entry bar is hidden until it is in use: `mvsChatToggle`, Enter or "/" opens the game's own entry, focused. Enter sends through the game. When the game closes the entry (after sending, or Escape) and focus leaves it, the bar folds away. Stands aside while Streamer Mode hides the chat. |
| `mvsQuestUi` | on | MVS quest window (see below) in place of `QFrameMC`. |
| `mvsIcons` | on | Row and mirror only. The page shows or hides its floating icons. |

New ExternalInterface callbacks:

- `mvsChatToggle()` returns `"open"` or `"closed"`.
  - When the entry is closed, it opens it.
  - When the entry is open and empty, it closes it through the game's Escape handling.
  - When the entry is open with text typed, it puts focus back in the entry.
- `mvsChatState()` returns `"open"` or `"closed"`. It always returns `"open"` while Mobile Chat is off.
- `mvsHudState()` returns a JSON string about the Mobile Layout HUD: `layout` (true while the layout is applied), `potion` (`hasItem` true when `actBar.i6` holds an equipped potion, `item` its name, `hidden` why the button is not showing or null, `visible`, `socket` true while the empty socket shows, `ring`, stage `x`, `y`, `w`, `h`, `deg` its direction from skill 1, `dashDeg` the dash direction), `actBarHidden`, `gold` (`scale` against the game's own, stage `x`, `y`, `w`, `h`, `centerX`, plus `barsCenterX` the middle of both bars together and `gapCenterX` the middle of the gap between them), or `"null"` on an error.
- `mvsUiPreset(name)`: `"recommended"` turns on every MVS UI option (the `mvsUi` master switch and every key under it) plus `mvsImproveFps` and `mvsJoystick`; `"stock"` turns all of those off. Each change is saved and applied at once as if toggled in Advanced Options (no relog; options marked "from the next game start" still need one). Before login the preset is kept and applied on the first frame the settings exist. Returns `"applied"`, `"pending"` or `"unknown"`.
- `mvsUiOptions()` returns `{ready, pending, options, effective}`: `options` maps every MVS option key to its saved value, `effective` to whether it is in effect now (false under `mvsUi` off), `pending` the preset waiting for login.
- Mobile Layout HUD (option `mvsMobileLayout`, with a switch per part below; all of it is undone when an option is off):
  - Potion (`mvsPotionSlot`): the skill cluster's sixth button (`liteAssets.mobile::SkillCluster`, ring child 5, which mirrors the bar slot `actBar.i6` with its icon, count and cooldown sweep and clicks it on tap) sits at the lower left of skill 1 (the big button), touching skill 1 and skill 2, at the small skills' size with a thin gold ring (`mvsPotRing`). The game shows that button only while a potion is equipped; otherwise a dimmed gold-edged socket (`mvsPotSocket`, not tappable) marks the spot. The dash turns clockwise from 50 degrees (its normal place, lower right beside skill 2) only as far as needed to clear the potion and the collapse handle. `actBar` itself is hidden. Off: the potion stays in the bar and the dash keeps 50 degrees.
  - Skills lift (`mvsSkillLift`): the cluster moves so the lowest button sits 4 px above the bar. Off: the game's own position.
  - Portraits (`mvsPortraits`): larger player and target portraits.
  - Gold (`mvsBigGold`): `mcInterface.mcGold` (coin and `strGold`) at 1.6x, keeping the stock gold's horizontal center (the middle of the bar between the class rank and XP bars), resting on top of the bars where it is wider than the gap, and left of `areaList`. The class rank and XP bars keep the game's own size and look.

- `mvsGuildOpen()` returns `"ok"`, `"null"` or `"error"`. It calls `World.showGuildList()`.
- `mvsWindowOpen()` returns `"1"` when a game window covers the play area, otherwise `"0"`. It checks:
  - `ui.mcPopup`: visible, on stage, not on frame 1, and its label is not `Init` or `House`;
  - `game.mcO`: visible and on stage;
  - `ui.ModalStack`: any visible child;
  - MVS's quest window (`mvsQuestUi`): on stage;
  - `game.mcGameMenu`: visible, on stage, on the `Open` label.
- Controller navigation in game windows (web/gamepad.js drives it):
  - `mvsPadTargets()` returns the tappable spots of every open window as `x,y,w,h,close` in stage pixels joined with `;` (`close` is 1 for a close button), or an empty string. A spot is a SimpleButton, a `buttonMode` sprite, or anything with a click, mouse down or mouse up listener. A big tappable holder is searched for the rows inside it first. Spots outside a mask are left out.
  - `mvsPadClick(x, y)` sends mouse over, down, up and click to the topmost spot at that stage point and returns `"1"`, or `"0"` when there is none. A made-up pointer press on the canvas does not reach game buttons on Android, so the press is made here.
  - `mvsPadTap(x, y)` is the press of the right-stick pointer: the spot at that point when a window is open, else the topmost tappable object under it (HUD buttons, NPCs).
  - `mvsPadLabel(label)` presses the button with that exact label in the open window: `equip`, `unequip`, or the game's own `q` and `e` category keys (hidden by the phone layout, still working).
  - `mvsPadState()` returns two characters for the page's frequent check: a window is open, a live monster is targeted.
  - `mvsPadCombat(op)`: 1 targets the nearest monster or attacks the one already targeted; 2 attacks, targeting the nearest monster first when none is.
  - `mvsPadWheel(x, y, lines)` sends a mouse wheel step to the spot at that point (it bubbles up to the list that scrolls).
- Streamer Mode also replaces the real character name and guild name in the text of `ui.mcOFrame` (Users list, Guild panel), `ui.mcPopup` and `ui.ModalStack`, every eighth pass.
- The quest window swaps "Loading quests..." for a plain line when the asked quests are still missing after 8 seconds.
- `mhPotQty` widens the potion button's count text when three digits do not fit.
- `mvsUiErrors()` returns `"<count>\t<last error>"`, for diagnosing the native rows and the quest window (errors there start with `quest `).
- `mvsQuestState()` returns a JSON string: `open`, `option`, `mode` (`l` In Progress list, `g` Loaded tab's giver list, `q` one giver's or the pinned quests), `count`, `selected` (QuestID or null), `status`, `canTurnIn`, `max`, `choice`, `pending`, `stepper` (`game`, `own` or null), `giver` (the recorded giver name, null when none), `drops` (`asked`, `got`, `monsters` with a drop table, `queued`), `shops` (shops indexed), `origins` and `originNames` (ItemID and name entries given through `mvsQuestOrigins`), `repeats` (quest errors not recorded because they repeated the previous one), `tab` (`loaded` or `inProgress`), `level` (`""` for the giver list, `pin`, or the giver's key), `givers` (givers recorded this session), `selectMode`, `picked`, `pinned`, `shown` (quest rows in the list), `job` (null, or `kind` `turnin`/`accept`/`abandon`, `done`, `total`, `pct`, `ok`, `skipped`, `cancel`), `jobMsg` (the result line of the last bulk run, shown for 8 s), `drag` (true while a row is being moved), `orders` (saved order counts: `p`, `l`, `g`), `dropAnim` (true while a dropped row settles), `memberIcon` (`native` when the client's member badge was drawn, `drawn` when the stand-in disc is used, null before the first member quest), `errors`, `lastError`. Quest errors identical to the one just before (same place and message) are counted in `repeats` instead of `errors`.
- `mvsQuestOrigins(json)` gives origin text for required items the game data says nothing about. The argument is a JSON object from key to a short string shown in the parentheses, for example `{"12345":"Treeant, 100%","Treeant Branch":"Treeant, 100%"}` (values cut at 60 characters). A key that is only digits once trimmed is an ItemID; any other key is an item name, matched against the item's `sName` trimmed, case-insensitive, with runs of white space as one space. An ItemID entry wins over a name entry. Entries add to the ones already given; a null or `""` value removes one; `""` or `"null"` as the whole argument clears them all. It returns `{"ok":true,"count":n}` or `{"ok":false,"error":...}` and redraws the open quest.

## Quest window (mvsQuestUi)

`questFrame` (every third frame) and an `Event.ADDED` listener on `ui.ModalStack` find the game's `QFrameMC`. With the option on, the frame is left in the ModalStack but hidden, and MVS's panel (`mvsQuestPanel`) is added to `game.ui` just above the ModalStack. Because the game's frame is still there, the game's own toggles keep working: the quest button calls `QFrameMC.open()`, which closes it, and the panel follows on the next check. Another window clearing the ModalStack closes it the same way. Turning the option off removes the panel and shows the game's frame again.

- Tabs: "Current Quests" is the title, 32 pt white in the game's title font (`LPFPanelBg.tTitle`), on its own board: a raised plaque with pointed ends centered on the frame's top border (at least 300 px wide, 46 px tall, from 18 px above the frame), drawn in the game's button red with the frame's gold border. The client has no separate title plaque symbol, so it is drawn. Two tabs sit above the list: Loaded (blue) and In Progress (green). In Progress lists every quest with a status. Loaded first lists the quest givers opened this session (newest first, at most 30), each with its art snapshot or a gold `!`, its name, the gold quest-giver sign and its quest count, plus "Pinned" at the top when any quest is pinned. A tap opens that giver's quests (second level, `sIDs` plus `tIDs` in progress, as the game shows them) under a Back row; tapping the Loaded tab again also goes back. One-time quests already done are left out, as the game does.
- Which tab opens: `QFrameMC.qMode` is internal, so the public `sIDs` decide. An NPC list (non-empty `sIDs`) records the giver and opens on Loaded, at that giver. The quest log (empty `sIDs`) opens on In Progress.
- Giver records: name and art come from the giver lookup (below). With no name the entry is the map name plus "quests" (`World.strMapName`), never a made-up name. The key is the name (or the map) plus the map, and a later visit replaces its quest IDs. QuestID to giver is kept for the session. A giver list reopened later, and pinned quests, load quests missing from `questTree` with the game's own `World.getQuests(ids)` (the `getQuests` request `World.showQuestList` sends), at most once per quest every 10 s, showing "Loading quests..." meanwhile.
- No reset: the tab, level, selection and list scroll are MVS state, not the frame's. When the game opens a new `QFrameMC` within 6 s of an MVS accept, abandon or turn in (or during a bulk run), the panel keeps them (a list from a different giver still switches to that giver). An accepted quest stays where it was and its row reads "In progress".
- Order: quest rows and giver rows (not "Pinned") carry a small gold three-line grip at their right end (hidden in Select mode). Pressing the grip picks the row up at once; a long press (450 ms, no movement) anywhere on the row does too. On pick-up the row lifts at once (1.04x, strong gold glow and drop shadow, 95% opaque), its grip lights up, and a gold outlined slot marks where it will land. It follows the finger on every frame and every move, the list keeps scrolling while the finger is near its top or bottom edge, and the other rows slide out of its way (each eases about 45% of the remaining distance per frame, about 120 ms; rows out of view jump). On release the row eases into its slot and back to full size (about 130 ms), then the order is saved, the list is rebuilt once and the landed row flashes gold (fading over 320 ms). Only the dragged row has filters, only on-screen rows are animated, and no list rebuild happens while a row is held or settling. The tap that ends a drag never opens the row. Quest order is saved per tab (`p` In Progress, `l` every Loaded list) as QuestIDs; quests never moved follow in the default order (ready first, then by name, on In Progress; the giver's order on Loaded). Giver order is saved as `g`, by giver name; givers never moved come first, newest first.
- Hints and bottom buttons: the bar under the list is raised 16 px and moved 12 px in so the frame's corner ornament stays clear. Hints there ("Tap a giver to open it. Drag the gold grip to move it.", "Drag the gold grip to move a quest.") sit on a dark strip with a thin gold border in 13 pt white.
- Select: the Select button under the list turns rows into checkable rows (it reads Done meanwhile). With a selection, Accept (n) counts the picked quests not yet accepted and Abandon (n) the accepted ones. Tabs or levels changing clear the selection.
- Turn In All and Abandon All (In Progress tab, outside Select): Turn In All is green when a quest is ready (`status` `c`). Abandon All first asks with the game's own two-button box (`new ModalMC()` with `btns` `"dual"`, `callback`, `params`, as the chat's guild commands do), in its own layer on `game.ui` above the panel (`mvsQuestConfirm`): a 55% black backdrop over the whole stage takes every tap, and the box is scaled 1.5x and centered on the stage. Yes starts the run. The layer goes when the box closes itself, 3 s after an answer at the latest, or with the panel.
- Bulk runs (Turn In All, Accept (n), Abandon (n), Abandon All) go one quest at a time, never in parallel. Each waits until the game's own cooldown has passed (`World.lock.acceptQuest` 1000 ms, `tryQuestComplete` 1250 ms, read from `lock[name].ts` and `.cd` so the game's "too quickly" warning is never hit), then calls `World.coolDown` and `World.tryQuestComplete(id, -1, false, 1)`, `World.acceptQuest` or `World.abandonQuest`, then waits for the quest's status or its turn-in item counts to change (4 s at most) and 300 ms (250 ms for abandon) before the next. Turn In All skips quests that need a reward choice (`oRewards.itemsC`) and ones `World.canTurnInQuest` refuses; Accept skips quests that fail the Accept checks or do not load in 4 s. While a run goes, the detail buttons are replaced by a progress bar with the percent and "Turning in 2 of 5: name", with Cancel (stops after the current quest); the tabs, list, Select bar and details do not take taps. At the end the bar shows the result for 8 s (or until OK), and skipped quests are also listed in the game's update line (`Game.addUpdate`). Closing the window stops a run.
- Pins: the "Pin Quest" button sits in the details header, centered in the free space between the quest title and status on the left and the giver picture on the right (the game's red button with a gold pushpin at its left; gold "Pinned" with dark text when on). It saves the quest per character (QuestID, name, giver name). Pinned quests show the same pushpin on their row and on the "Pinned" entry, survive relog, and are listed under "Pinned" on the Loaded tab, where they can be accepted without the NPC (their data loads by ID as above). The description wraps beside the giver picture and runs full width below it, so title, status, description, required items and reward tiles fit without scrolling for a typical quest.
- Member quests (`bUpg` 1, whether or not the player is a member): the client's own round gold dragon badge, the one the item preview shows on member items (`LPFFrameItemPreview.mcUpgrade`, built once through `getDefinition` and drawn to a 64 px bitmap shared by every row), sits left of the quest name on its row (26 px) and left of the title in the details (28 px). If the class cannot be built, a plain dark disc with a gold ring stands in and the error is noted.
- Standing cost: the unforced change check (`qpSignature`) runs at most four times a second, and the title and its plaque are cached as bitmaps (`cacheAsBitmap`) so their drop shadows are not redrawn every frame.
- Saved settings: `game.litePreference.data.mvsQuestPrefs`, an object keyed by the character name (`myAvatar.objData.strUsername`, lower case) holding `order` (`p` and `l` arrays of QuestIDs, at most 300 each, and `g`, giver names, at most 100) and `pins` (at most 50 `{id, n, g}`), flushed after each change.
- Size: about 894 px wide (the 958 px stage less room for the dragons). The frame starts at stage y 23 (3 px margin plus 20 px for the dragon heads and the close button), so it may cover the portraits, and ends 6 px above `mcInterface.actBar` / `mcMenu` (at most stage y 486, never above y 400).
- Art: `LPFPanelBg` sized the way `LPFPanel.drawBG` and `MailWindow` do it (frame, bg, `btnClose`, dragons). The quest name uses a detached `LPFPanelBg.tTitle` (the game's title font) for ASCII names. Body text uses `liteAssets.draw.MailArt.tf`. Gold, XP, AC and reputation are `liteAssets.draw.MailCard` cards, the mail's reward cards (XP with the `iXP` icon). Item rewards are rows with the item's icon (`MailArt.itemLinkage` / `MailArt.icon`, `Game.getIconBySlot` for enhancements). The multi turn-in stepper is the game's `liteAssets.mobile.TurnInStepper`. Each has a drawn fallback.
- Actions: Accept checks the same conditions as `QFrameMC.btnAccept`, then `World.coolDown("acceptQuest")` and `World.acceptQuest`. Abandon is `World.abandonQuest`. Turn In checks `World.coolDown("tryQuestComplete")` and `World.canTurnInQuest`, and requires a chosen reward when `oRewards.itemsC` is set. It then calls `World.tryQuestComplete(id, choiceItemID, false, qty)` with the stepper's value. The max comes from `World.maximumQuestTurnIns`.
- Quest giver (NPC lists only): map NPCs open their list from a map script (`World.showQuests`) while their dialog is up, either the map's `Apop` in `world.FG` (`o.npcLinkage`, art in `npc.npcLeft` / `npc.npcRight` `.npc`) or the newer `apopCore` at `game.apop` (`txtName`, NPC art as child 0). Any such dialog in `world.FG` counts, not only its first child. While one is up, its name and art are read every 400 ms and kept for 6 s (the dialog may change scene or close when its Quests button is pressed). The last one seen in the 4 s before the list opened gives a snapshot of the NPC art (`BitmapData.draw` at 96 px: the whole art when it is at most 1.6 times as tall as wide, else the top of the figure) and its name. Nothing is drawn at the top left of the frame. Name order: `apopCore.txtName` (set from the apop data's `strName`); for a map `Apop` (no name field: `Apop.update` only takes `npcLinkage`, `npcEntry`, `cnt`, `scene`, `frame`), a text field in its dialog whose instance name contains `name` or `npc`, then `npcName`, `strName`, `sName`, `strNPC`, `strTitle` or `title` on its data object `o`, then the name kept while the dialog was up, then the single-line text with the largest on-screen size in the dialog (text fields by font size times scale, and static text, which map dialogs often use, by height), leaving out the NPC art, button clips and button words such as Quests, Shop or Back. Nothing found: the giver is recorded as the map name plus "quests". The quest details show the giver at their top right (a 74 px framed picture, or a gold `!` when only the name is known, with the name in 15 pt gold under it, 120 px wide; the title, status and description lines wrap short of it), from the session's giver records or, for a pinned quest from an earlier session, the giver name saved with the pin.
- Required items: each row has the item's type icon in a slot (as the reward rows), the name, the origin in parentheses when known, and have / need. Origins come from what the game has shown this session, first hit wins: monster drop tables (`"Monster, rate"`, the best rate, `+N more` when several drop it), another loaded quest's rewards (`Reward: <quest>`), shops opened this session (`World.shopinfo`, `Merge:` when `Game.isMergeShop`, else `Shop:`), then `mvsQuestOrigins` (by ItemID, then by name). Unknown stays blank. Quest temp items (`bTemp`) are not in the server's monster drop tables (seen on the phone: Treeant Branch in /farm), so those need `mvsQuestOrigins`.
- Drop rates: while the window is open, MVS sends the request of the game's own monster Drops window (`getMonsterDrops` with a `MonMapID`) once per monster kind on the map (at most 16, 700 ms apart, 5 s timeout), and reads any reply that has `MonMapID` and `items`, including the ones the player's own Drops window gets. Rates use the Drops window's rounding (`iRate`, divided by `iQty` when `bVaryQty`, at most 100%). Tables are kept by `MonID` for the session.
- Close button: `LPFPanelBg.btnClose` at 1.6 times its size (right edge and middle kept), pushed back on screen if needed, with a transparent round hit area of at least 52 stage px over it. The drawn fallback X has a 21 px radius.
- Item details: every required-item row and every reward row is tappable and carries a small "i" left of its count. A tap (not a drag: `qpEat`) opens a popup in its own `LPFPanelBg` frame above the panel ("Item Details", same big X, a tap on the dimmed area outside closes it). A choice reward is still chosen by a tap on the row; its "i" end (the last 18 px before the count) opens the details. The popup shows the item icon, name and tags (`bCoins` AC item, `bUpg` Member only, `bTemp` Temporary item, `bHouse` House item, `iStk` stack size), then the game's own item text from `Game.getItemInfoStringB` (requirements, type, level, stack, rarity, `sDesc`; its name line removed and font sizes raised by 4). If that throws or the item has no `sDesc`/`sType`, a plain list of type, `Game.getRarityString`, `iLvl` and `sDesc` is shown instead. Weapons and armor with `EnhID` add the enhancement name (`World.enhPatternTree`, `Game.getDisplayEnhName`) and, for weapons, the damage range computed as `Game.getItemInfoString` does (`getBaseHPByLevel(EnhLvl)`, `iRng`, `sElmt`). Boosts come from `sMeta` through the game's `liteAssets.draw.BoostIcons.parse` with its boost art (`damageBoost`, `classBoost`, `goldBoost`, `repBoost`, `xpBoost`). Wearable items get a Preview button that opens the game's `qRewardPrev` (the item worn, Try and Wiki).
- Quest tracker: while the panel is open, the game's own tracker (`ui.mcQTracker`, "Current Quests:") is made fully transparent and takes no taps; its alpha and mouse settings come back on close. Its `visible` flag (the player's tracker setting, which `World.acceptQuest` also toggles) is not touched.
- Refresh: a signature of the quest IDs, their status and the held counts of their turn-in and required items. A change runs `World.checkAllQuestStatus` and rebuilds the panel.
- If building the panel throws, that `QFrameMC` is shown as usual and marked so MVS leaves it alone.
