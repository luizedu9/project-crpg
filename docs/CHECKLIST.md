# Manual checklist

What only a person can check in Godot: looks, feel, input and UI flows. Rule numbers and outcomes are covered by the
Core tests (`dotnet test`) and are not repeated here. Untick an item when a change touches it; add new items to the
matching section and remove the ones that no longer apply (PROJECT_SPEC §11.3).

**How to run:** pick an encounter with `-- --encounter=res://content/encounters/<name>.tres` (add `--players-ai` to
watch AI vs AI, `--seed=N` to replay). `sandbox` has every hero and enemy on water, oil and rubble; `training_ground`
has constructs that never act. `-- --campaign` starts the campaign (add
`--encounter=res://content/campaign/<map>.tres` to start at that part); the Ruined Village is the exploration map.

## 1. Start and run
- [ ] Launching the game opens the start screen (title, Campaign, Select map, Exit game); Exit game closes it.
- [ ] Select map lists "Part 1 - Forest Road", "Part 2 - Ruined Village", "Part 3 - Chapel Crypt", then Sandbox and
      Training Ground; a part starts the campaign on that map with the heroes at its start; Sandbox / Training Ground
      open that map; Back / Esc returns to the start screen; Restart on the end screen replays the same map (a
      campaign begun at a part restarts at that part).
- [ ] In battle, the top-right gear menu's Main menu asks "Leave this battle…?": Stay keeps playing, Leave opens the start screen;
      the gear is hidden on the end screen, whose Main menu button also opens the start screen.
- [ ] The project opens in Godot with no import or C# errors in the Output panel; the FileSystem dock doesn't show
      `src/` or `tests/`.
- [ ] A battle prints `Encounter: <name>, seed: N` at the start and `Battle over in round R: <Faction> wins.` at the end, with no
      errors in between; `--seed=N` with that number replays the same opening.
- [ ] Every map opens: the three campaign parts, Sandbox, Training Ground. Each starts with the four heroes.

## 2. Board and camera
- [ ] The map is centered; floor, walls and village tiles are crisp (no blur); highlights stay aligned with the cells
      while panning and zooming.
- [ ] Each map has its own placeholder tiles, and walls and pits read as such: Forest Road (dirt road, pines, ferns),
      Ruined Village (grass, dirt streets, cobbles, stone cottages, pale chapel stone), Chapel Crypt (flagstones, carved walls, dark pits), Training
      Ground (sand, palisade), Sandbox (grey test checker). Floor variants don't form visible stripes or patterns.
- [ ] Props (trees, bushes, rocks, fences, crates, stall, well, carts, hay, graves, chapel furniture, carpet) sit on the
      floor around them with no square of a different floor behind them; their shadows are soft and dark, not
      coloured; units can't walk through them (except the carpet and grave mounds) and the same ones still block sight.
- [ ] Camera: WASD and middle-drag pan, the mouse wheel zooms.
- [ ] Move mode: a blue border around the reachable area, no fill; the ground is readable inside it.
- [ ] Targeting: one orange border around the whole range; inner corners are closed (no notches); every border has a
      thin dark edge that reads on grass and stone.
- [ ] A ranged ability hovering a valid target draws a white line to it; a blocked line turns red and stops at the
      first blocking cell.
- [ ] Editing `content/themes/HighlightStyles.tres` changes the highlight colors.
- [ ] Clicking HUD buttons never also clicks the board underneath.

## 3. Units and animation
- [ ] Every unit shows its sprite and portrait; the Sling has no sprite yet (its name shows in the inventory slot).
- [ ] New unit art reads at battle zoom and shows each hero's schools: Vanguard — plate knight, violet crest and two
      violet gravity motes orbiting, chest sigil, blue-white burst on the strike; Emberwarden — orange hood and cloak
      lined frost-blue, flame in the off hand, frost flecks, teal sash; Arcwright — white-bearded scholar in a navy
      robe, copper coil pack with a crackling arc, glowing gold pendant, goggles; Stonewright — stocky, red beard, stone
      pauldron, apron and a bandolier of three coloured vials, orbiting pebbles. Enemies: ash-grey Ash-Kin with ember
      eyes (Marauder: flame mohawk and cracks; Skirmisher: hood, red scarf, quiver; Pyromancer: horned crimson hood,
      fire in hand), rock-backed Crag Hound, Volt-Caller in a slate robe with lightning trim and sparking rods, Tide-
      Shaper (now its own sprite) in a teal hood with a water orb, and a barrel-and-sack Training Construct. Each
      unit faces, walks, flinches red and falls over cleanly.
- [ ] Idle breathing while waiting, a walk cycle cell by cell, facing the way it walks or attacks (8 facings, mirrored
      where missing).
- [ ] Attacks: wind-up → strike or release → recover; projectiles fly to the target before the hit or miss plays; melee
      hits show a white impact ring.
- [ ] Hit: red flinch (gold flash on a Critical); Miss: the target sidesteps; defeat: death animation, fade-out, and the
      cell is free.
- [ ] Casting: casters move their arms for spells — a hand thrust for bolts and touches (glow in the hand), both arms
      raised for auras, walls and spells around them, a wind-up and sweep for whips, cones and thrown flasks. The
      Stone Colossus slams instead; weapon spells (Momentum Strike, Dissolve) swing.
- [ ] Spell effects match the spell (each school in its colour; no white ring left on any spell):
      bolts and shards fly (Thermal Bolt, Stone Shard, Flare, Flashpoint, Shroud, Fling's tumbling rock), flasks are
      lobbed and splash (Acid Flask, Oil Slick, Quicklime, Smoke Pot); auras light exactly the cells in range — Magnetic
      Aura (blue, radius 2, orbiting field motes and crackling arcs), Luminous Aura (gold, radius 2), Eclipse (dark,
      drawn in), Tremor and Repel (radius 1 burst), Gravity Well (radius 3, spiralling in), Freeze, Boil, Drop, Fracture
      (radius 1 at the target); cones fill their 53° wedge 3 cells long (Gust streaks, Tidal Wave rolling waves,
      Endothermic Cone frost); Water Lash is a wavy water whip with a splash; Gravitic Pull a violet tendril that
      pulls back; Searing Beam a gold beam; Stone Pillar, Stone Wall and Cryo Barrier rise out of the ground (walls three
      cells wide, square to the caster), Piezo Spike stabs up, Pin and Ice Grasp close claws; transfers stream motes
      (Thermal Transfer, Draw Water arcing, Slipstream, Static Bolt, Refine gathering in); shields and buffs ring the
      unit with motes and a shell (Cryo Shell when it reacts, Stoneskin, Bulwark, Levitate up, Weigh Down down, Tincture green).
      Damage numbers appear as the effect lands, and effects fade without leaving anything behind.
- [ ] Weapons are hidden while idle, walking or casting; a weapon attack (or opportunity attack) shows the weapon's own
      sprite at the hand for the swing, then hides it; after equipping another weapon, the next attack shows the new one.
- [ ] The acting unit has a yellow ring at its feet; HP bars follow each sprite's height and update in step with hits
      and heals.
- [ ] Pushed, pulled and slid units move cell by cell; a collision reads clearly.
- [ ] Clearing `VisualScene` on a unit in `content/units/*.tres` brings back its shape; setting it again brings back the
      sprite.

## 4. HUD
**Turn order**
- [ ] One square portrait per unit in initiative order with `hp/max` under it; ally frames blue, enemy frames red; the
      acting unit's frame gold, thicker and larger; units without a portrait show initials on a faction-tinted square.
- [ ] Each portrait has the reaction diamond in its top-right corner: violet while ready, dark after an opportunity
      attack or reaction spell, violet again at that unit's next turn start.
- [ ] HP under a portrait changes in step with the board; a defeated unit's portrait disappears.
- [ ] Hovering a portrait shows nothing; right-clicking it opens the unit sheet (see Unit sheet below).
- [ ] No empty turn order bar shows while the initiative dice roll; while exploring there is no turn order bar at all.

**Party panel (left)**
- [ ] Top-left: a narrow column of hero portraits with `hp/max`, no names, in every battle and while exploring; the
      panel doesn't cover the inventory (which opens to its right).
- [ ] Exploring: the leader's frame is gold; clicking a portrait makes that hero the leader. In combat the acting
      hero's frame is gold, the other fighters' red; heroes left out are blue, sneaking ones violet.
- [ ] HP on the portraits changes in step with the board; a fallen hero's portrait dims; the reaction diamond shows
      only on heroes in a fight.
- [ ] Right-clicking a party portrait opens that hero's unit sheet; hovering it shows nothing.

**Unit sheet (right click)**
- [ ] Hovering a unit on the board shows only its name (a Downed hero "Name · Downed, Bleeding N"; a vendor
      "Vendor · click to talk"; a Stone Wall or Cryo Barrier its HP), plus the terrain line in combat.
- [ ] Right-clicking a hero, enemy or townsperson — on the board, in the turn order or in the party panel — opens a
      window in the middle of the screen: portrait, name, faction; one row of icons with HP (red heart, `hp/max`),
      Defense (round buckler, one number) and Stride (running figure) — no thermal text, the Thermal bar shows it;
      attribute icons; resistance / vulnerability icons when it has any; Mana / Kinetic / Thermal bars; tokens left (the acting unit),
      reaction; equipment by slot; abilities; spells; conditions with their text. Long spell lists wrap.
- [ ] It updates after each action while open; right-clicking another unit switches to it; ✕, Esc or a right click on
      empty ground closes it (Esc then cancels nothing else); clicks on the window never move or act on the board.
- [ ] Right-clicking empty ground with no sheet open still cancels (move or ability targeting); right-clicking a unit
      while targeting opens its sheet instead (Esc still cancels). A hidden ambusher can't be right-clicked to reveal it.
- [ ] Clicking any portrait — party panel or turn order, hero or enemy — glides the camera to center that unit; it then
      stays put (WASD pans freely). Exploring, clicking a hero also makes it the leader.
- [ ] Hovering a unit on the bottom (or right) screen edge: the hover tooltip flips above (or left of) the cursor and
      stays fully on screen, windowed and full screen.

**Action bar** (own turn only; hidden on enemy turns, while actions play and after the battle)
- [ ] Status row: weapon icon (fist when unarmed), three token pips (spent ones dark) with no reaction diamond beside
      them, Stride points, Mana, Kinetic and the thermometer (ice below 0, fire above, plain at 0) with `value/limit`; each has a tooltip.
- [ ] Buttons are grouped by weapon and by school popup (Kinetic, Gravity, Thermal, Flow, Electric, Light, Matter,
      Chemistry); empty groups are hidden. The unarmed Strike shows only
      when no weapon is equipped (unequip a hero's weapon: Strike appears; equip it again: Strike goes). The Stonewright's Matter button shows a
      boulder and its Chemistry button a green flask; the Arcwright's Light button a sun with a dark crescent;
      the Vanguard's Gravity button a purple orb (not the Kinetic spark).
- [ ] Every button's tooltip: name, cost icons as token pips plus `Mana`, `Kinetic`, `heat` / `cold`, `water N`,
      `stone N`, `charged 1`, `rubble 2` or the Reagent; school · delivery, range and roll; a readable effect line (no
      raw type names); the description. A second weapon attack shows ◆◆ after the first.
- [ ] Disabled buttons say why on hover (e.g. "No ammunition", "Missing Reagents in your bag", "Not enough plain ground
      beside you (needs N cells within 1)", "No Charged unit within 2 (you included) to spend").
- [ ] With too little Mana a spell shows a red `N HP` cost and "+1 Corruption".
- [ ] The reactions button opens a panel of the unit's reactions as toggles; "offered when…" texts match the Rulebook
      triggers.
- [ ] Every spell button has its own icon (no blank or fallback square), readable at bar size: the Gravity (purple),
      Light (gold; darkness spells violet), Matter (stone), Chemistry (green) icons, Repel, Boil and Freeze.
- [ ] The bag button (tooltip "Inventory (I)") and the hourglass End Turn ("End Turn (Space)") work; icons are crisp,
      centered, and dimmed when disabled.

**Inventory (I)**
- [ ] HUD text is whole at any window size (try a smaller, non-1920×1080 window): the tails of g, y, p, j and the
      bottoms of ( ) show in the unit sheet, hover tooltip and panels; portraits (turn order, party panel), ability
      icons and loot / shop / trade item icons stay crisp pixel art, not blurry.
- [ ] Every HUD panel, popup and hover tooltip has a solid background (party panel, turn order, unit sheet, action
      bar and its school popups, inventory, loot, trade, shop, menus, dice cards, end screen); only the combat log
      stays see-through. A tooltip over another panel is easy to read.
- [ ] With the mouse over any HUD element (inventory, action bar, log, party panel, turn order, menus) nothing shows on
      the board behind it: no hover outline, path, area, sight line or "Can't walk there" / "Outside the map" text;
      moving back onto the board brings the preview back at once.
- [ ] The inventory panel is opaque (the board doesn't show through) with a thin border. Dragging its title bar (move
      cursor) moves it without changing its size (also after switching heroes); it can't be dragged off screen; clicks on it don't reach the board; closing and reopening keeps
      the new place.
- [ ] Equipment slots on the left (body slots, hands, Ammunition), the bag on the right with icons and quantities;
      a two-handed weapon shows the left hand as blocked.
- [ ] Hovering an item shows its tooltip (kind, slots, abilities or effect; Reagents "Spent by Chemistry spells") and
      the slots it fits turn green.
- [ ] Clicking a bag item equips or loads it; clicking a filled slot unequips it; double-clicking a salve or shard uses
      it (nothing happens when it would have no effect); the window stays open after each change.
- [ ] `I`, `Esc` or right click close it; it doesn't open on enemy turns or while actions play; opening it while
      targeting cancels the targeting.
- [ ] Each hero starts wearing its armor (Chest) and playstyle piece: Vanguard Chain Shirt, Buckler (left hand),
      Momentum Greaves (Feet); Emberwarden Leather Jerkin, Salamander Torc (Neck); Arcwright Spellweave Robe, Conductor's
      Circlet (Head); Stonewright Leather Jerkin, Mason's Gauntlets (Hands), Tower Shield in the bag. Long names fit the
      small body-slot buttons (or are readable on hover); every new item shows its icon (robe, jerkin, chain, scales,
      buckler, tower shield, greaves, torc, circlet, gauntlets; tonic yellow, draught teal, phial violet, stoneskin grey).
- [ ] Gear tooltips read `While worn: +5 Defense`, `+2 Defense · −1 Stride`, etc. Equipping or removing armor / a shield
      changes the Defense shown on the unit sheet at once; the Tower Shield or Scale Mail lowers the Stride shown by 1.
- [ ] The Vanguard swapping to the Javelin puts the Buckler back in the bag (Defense 16 → 15).
- [ ] The playstyle consumables (Kinetic Tonic, Tempering Draught, Static Phial, Stoneskin Draught; 2 each) work by
      double-click in combat (◆), show their effect as floating text, and say "Only in combat" while exploring.

**Dice tray, log, floating text, end screen**
- [ ] Initiative cards roll side by side at the start; attack cards show `Against Defense N`, the d20 lands, then the
      outcome; damage, collision, healing and mana cards follow; Space skips a tumbling die (it never also ends the
      turn); `Advance = Wait For Key` on `Root/DiceTray` waits for Space.
- [ ] The combat log keeps pace with the animations and auto-scrolls; it reads in Rulebook terms: `Critical!`, `Hit`,
      `Graze (half damage, no condition)`, `Miss`; `strides (N movement)`; `is moved N cells` / `collides with …`;
      `spends 2 Mana`, `spends 4 Kinetic`.
- [ ] The combat log resizes: hovering its left edge, top edge or top-left corner shows a resize cursor; dragging
      changes width / height (right and bottom edges stay put; it stops at a minimum size and the screen edge); text
      selection inside still works.
- [ ] Floating text for damage, heals, costs, resource changes, conditions gained and lost, reactions and pushes; a
      round-end summary floats one net result per unit; thermal tints units blue (cold) or red (hot).
- [ ] Defeating an enemy logs `The party gains N XP` after its drops; a hero crossing a level logs `… reaches level N!`
      and floats `Level N!` over it (Rulebook §3.4).
- [ ] The unit sheet (right click) shows a hero's `Level N · XP / next XP` under its name and an enemy's `Worth N XP`;
      the XP survives moving to the next campaign map and a save / load.
- [ ] When one side is wiped out, a dimmed `Victory!` or `Defeat` overlay shows the round; the board can't be clicked;
      Restart starts a fresh battle with no errors.

## 5. Player turn and targeting
**Moving**
- [ ] Hovering a reachable cell draws the real path and shows `Move N · Stride ◆ · X left` (or "no token" while the
      current Stride still has points); rubble on the path shows its double cost; a path never continues past oil.
- [ ] A long click-move spends two or three Stride tokens in one go; the border grows to what the tokens allow.
- [ ] A path that provokes an Opportunity Attack warns about it.
- [ ] Space or End Turn passes the turn; turns never end by themselves.

**Previews**
- [ ] Single target: `Hit N% · Graze N%` (or `No roll`), the damage range, `Cost: ◆◆ + 1 Mana + 4 Kinetic`, and for a
      condition spell `On a Hit: <condition> (a Graze gives none)`; a buff on an ally shows `Gives <condition>`; an
      invalid target shows the reason instead.
- [ ] Areas (Flashpoint, Endothermic Cone, Tidal Wave, Gust, Freeze, Gravity Well, Tremor, Eclipse, Flare): the cells are
      tinted; each unit reached is listed with its odds, allies marked `(ally!)`, objects `(object): no roll`; then the
      damage with `(Graze: half)` and your thermal afterwards; an empty area says `… reaches nobody here`.
- [ ] The area odds on a unit match its single-target odds (a Dazzled caster or a Levitated target changes both).
- [ ] Cell spells: Cryo Barrier and Stone Wall tint the 3 cells on a straight neighbour; Stone Pillar, Condense, Draw
      Water, Boil and Quicklime tint the hovered cell with name and cost, or say why not.
- [ ] Arc Discharge: "Then may jump to: …" lists up to 3 enemies and tints their cells.

**Multi-step picks** (Escape always goes back one step)
- [ ] Flashpoint over wet cells: after the target, the wet cells are outlined; clicking marks them orange (again to
      unmark); clicking the target again, or the second pick, casts. With no water it casts at once.
- [ ] Condense and Draw Water: the dry cells beside the target are outlined; pick them, then click the target again.
- [ ] Stone spells: the suggested stone cells are outlined (your cell first); after the target, click cells to pick
      stone, then the target again; the used cells show rubble.
- [ ] Refine: the rubble cells are outlined and the tooltip counts the picks.
- [ ] Ground Slide: the unit, then a cell up to 3 away in a straight line (path tinted), then the stone.
- [ ] Shift Mass and Conduit Line: the second click shows the valid second units.
- [ ] Light spells with two Charged units within 2: their cells are outlined and the tooltip asks which one pays.

- [ ] Downed hero (Rulebook §3.3): its conditions end and its thermal/kinetic bars empty; "Downed · Bleeding 3" floats, the figure lies on its cell dimmed (last death frame)
      and stays down when hit ("Bleeding N" floats); its portrait stays in the turn order, dimmed in the party panel;
      its hover reads "Downed, Bleeding N" (or "stabilized").
- [ ] No Aid group on the action bar. Clicking a Downed ally opens a small menu at the mouse with Stabilize (◆) and
      Administer (◆◆); from afar both are greyed ("out of range"); Administer is greyed with "No Vitality Salve in
      your bag" when the hero has none; on a stabilized ally Stabilize says "Already stabilized". Administer (or
      Cauterize / Tincture) stands the ally up ("Back up").
- [ ] A Downed hero whose Bleeding runs out: "Unconscious" floats, the figure keeps lying on its cell, its portrait
      leaves the turn order; hovering it reads "Unconscious"; enemies ignore it. After the fight is won, Downed heroes
      stand with 1 HP before Field Rest; the Unconscious one stays down.
- [ ] Exploring, clicking the Unconscious hero opens a menu listing each standing hero's Rousing Draught (every hero's
      inventory shows one at the start; no vendor sells it); choosing one stands the hero up with 1 HP ("Back up")
      and the draught leaves that bag. Changing maps carries the Unconscious hero along, lying on an entry cell.

## 6. Terrain, objects and conditions
- [ ] Ground: water (ripples), ice (pale cyan, cracks), rubble (stones), oil (dark sheen), burning (flicker); area
      effects: steam and smoke (puffs), darkness (dark veil). Each is distinct and readable under units and highlights;
      "Fire!", "Smoke!", "Darkness!" float where they appear.
- [ ] Hovering a cell shows its terrain lines with the round ends left, which count down each round; move and unit
      tooltips add the lines for their cell.
- [ ] Cryo Barrier, Stone Pillar and Stone Wall show their own visuals; a melting barrier turns into water tiles; a
      destroyed stone object leaves rubble.
- [ ] Condition chips above the HP bar: red harmful, green helpful, blue Wet / Charged / Levitated; several sit side by
      side, centered; Corruption shows its stacks (`Cr2`); Heavy replacing Buoyant swaps the chips; they don't overlap
      the turn order or floating text badly; all clear when combat ends.

## 7. Reactions
- [ ] When a player unit may react, the battle pauses and a prompt opens; the title starts with the window:
      `Opportunity attack · …`, `Before the roll · …` ("The d20 hasn't been rolled yet."), `Before effects · …` ("The
      outcome is known; no damage, condition or movement has applied yet."). The action bar is hidden meanwhile.
- [ ] Several heroes able to react get one column each; picking a spell in one column greys it out in the others;
      two different reactions confirmed together both apply.
- [ ] A reaction switched off in the reactions panel is declined without a prompt.
- [ ] A unit holding a bow or sling makes no opportunity attack when an enemy walks out of its reach (a javelin still
      thrusts).
- [ ] Training Constructs (`training_ground`) never make an opportunity attack: walking out of their reach is free.

## 8. Exploration (Part 2 - Ruined Village)
- [ ] The party stands on the west road; no fight starts; no vision cones show; no action bar; the leader's party portrait
      frame is gold.
- [ ] Linked, C puts the whole party in stealth (log: "<hero> sneaks" for each): each Ash-Kin now shows a pale yellow
      vision cone cut by walls; C again hides them (log: "… stops sneaking"). Also works while a fight runs for the
      selected outside hero (cones of enemies outside it).
- [ ] In stealth the heroes outside combat crouch (shorter, a little wider, faint, feet on the ground) and walk at half
      speed with a slow walk cycle; C again stands them up and they walk at full speed. A hero joining a fight stands.
- [ ] Under the party portraits, side by side: a chain button and a formation button (four blocks in a row), each with a tooltip.
- [ ] The formation button switches to a 2×2 icon and the standing party re-forms two abreast (the leader front left);
      walking, they go in single file, then form two abreast again when the leader stops (in line where there's no
      room); clicking again returns to single file.
- [ ] 2×2: after a single step (straight or diagonal) the others re-form around the leader.
- [ ] 2×2 on the Forest Road: every hero moves one cell at a time (no jumps of two cells); nobody drops behind while
      walking; sneaking, they stay in line until the walk ends.
- [ ] The chain button turns into a broken chain (formation button disabled): a click walks only the selected hero;
      picking another portrait and clicking walks that one while the first keeps going. C sneaks only the selected hero
      (only it crouches; cones show while anyone sneaks); an unlinked sneaking hero walks at half speed alone.
- [ ] Clicking the broken chain links the party again: the others walk back into formation behind the selected hero,
      even from far across the map.
- [ ] A hero placed alone in stealth near a fight that starts stays out of it (its portrait frame stays violet), keeps walking while
      sneaking within 10 cells, and joins when a cone sees it or when C makes it leave stealth there. A hero not in
      stealth walking within 10 cells joins at once.
- [ ] During a fight both party buttons are disabled; outside heroes sent somewhere keep walking after you click a
      fighter's portrait.
- [ ] Patrols move noticeably slower than before (a step, turn or wait every 2.5–5 s).
- [ ] Clicking walks the leader with no limit and the others follow in formation; clicking elsewhere mid-walk changes
      course; Esc stops; walking back through the line swaps places; after a fight the next walk gathers the line.
- [ ] Clicking to walk never moves the camera (the party can walk off screen); Tab or a portrait click changes the
      leader and centers the camera on it once.
- [ ] Patrols keep stepping, turning and waiting near their posts, cones turning with them.
- [ ] In stealth, when "!" floats over a spotter its cone (turned the way it now faces) reaches the spotted hero; then
      the heroes in the fight stand; the cones stay only while a hero outside the fight still sneaks.
- [ ] Walking into a cone stops the party, "!" floats over the spotter, the log says who spotted whom; the initiative
      dice of everyone in the fight land together.
- [ ] A hero far from the fight is left out: its portrait frame stays blue (not red); clicking it walks it in real time while the
      fight goes on; coming within 10 cells of a fighter makes it join (its die rolls). Enemies outside join the same
      way.
- [ ] `ShowCombatRange` in battle settings draws one red area around all fighters.
- [ ] The fountain: a round stone basin over 3×3 cells in the middle of the plaza (cracked rim, lily pads, a broken
      spout); it can't be walked through but can be seen over (its spout blocks sight). The puddles around it are wet:
      water to draw for Flow spells; fire on a wet unit there raises steam.
- [ ] A fallen unit leaves a loot sack (burlap, tied neck, a coin and a red gem peeking out) in the lower-right corner
      of its cell, bobbing gently over a shadow with a glint now and then, readable on every map; after a won fight the Loot window opens by itself (one row per stack, "Give
      to" with the leader first); Take and Take all give the stacks; Close / L / Esc leave the rest; L reopens it while
      exploring and does nothing during a fight.
- [ ] After a won fight: "Field Rest and Attunement" in the log; steam clears, barriers melt into water; water, oil,
      rubble, pillars and walls stay on the map. No Field Rest after a lost fight.
- [ ] While exploring, equipping and double-clicking consumables in the inventory are free.
- [ ] The last group's Marauder is an "Elite Ash-Kin Marauder"; beating every group ends with Field Rest and exploring
      goes on (no Victory screen).

### Campaign (main menu → Campaign)
- [ ] Campaign opens the Forest Road.
- [ ] Forest Road: a long dirt road winding east through pines and bushes, ferns along the edges; no vision cones show
      anywhere, and no enemy is visible.
- [ ] Near the road's end, walking past the fern hollows makes four Ash-Kin appear with "!" (two Marauders, a Skirmisher,
      a Pyromancer); the fight starts, no surprise round. Hovering a hollow before that shows nothing.
- [ ] After the ambush: "Field Rest and Attunement", the loot window, and exploring goes on (no Victory screen).
- [ ] South of the road's end: a camp (tent, campfire, crates) with Wren the Traveller (wide brown hat, beard, vest, apron, greener
      tint); hovering says "Vendor · click to talk"; clicking walks the leader to the cell in front of Wren; the
      greeting opens with "Show me your wares" / "Goodbye"; clicking elsewhere on the way cancels the talk. The wares
      show "Arrow ×10", "Thermite Arrow ×5", "Scraps ×10", "Lead Slug ×5" and Minor / Standard salves and shards with
      the Rulebook §8.7 prices; buying a bundle adds the whole bundle to the bag.
- [ ] Wren's wares have icons and "N left"; the Buyer picker shows each hero's gold.
- [ ] Wren also sells the four playstyle consumables, the four armors and the two shields; a bought armor goes to
      the buyer's bag and can be equipped from the inventory.
      Buy takes the gold from that hero and the item lands in its bag (I shows it; the inventory title shows the gold);
      the window stays open and keeps its size (the list scrolls when it is longer); a sold-out row says "sold out"; Buy is greyed with "Not enough gold" when the
      hero can't pay. The log says who bought what.
- [ ] T opens Trade: From / To pickers, the giver's gold with an amount and Give gold, one row per bag stack with
      Give 1 / Give all; the window keeps its size after each hand-over (long bags scroll); picking the same hero greys the buttons; T or Esc
      closes it; T does nothing during a fight.
- [ ] The signpost north of the road: hover says "Signpost — click to read"; clicking walks the leader beside it and a
      window says "Village ahead."; OK or Esc closes it.
- [ ] The road's last two cells glow gold and pulse; hovering one says "To the Ruined Village" above the walk; stepping
      on it loads the Ruined Village with the party on the west road, HP, mana, bags and gold as they were.
- [ ] Ruined Village: the west edge cells glow ("Back to the forest road"); going back shows the forest as it was left
      (the ambushers' bodies gone, uncollected loot sacks still there, Wren's stock as left), then return again.
- [ ] Ruined Village: forest all round; the top and bottom edges can't be walked, so the way east runs through the
      village. Stone cottages without roofs (floorboards, crates, tables, woodpiles inside; burned ones with charred
      boards and fallen beams) line the streets; a farmyard with hay bales and a cart north of the plaza, a vegetable
      garden behind a picket fence south of it; the plaza has stalls, crates and a cart. No prop sits on a square of
      the wrong ground.
- [ ] Three burned cottages still burn: flames flicker on fallen beams and on a wall (with smoke), neighbouring fires
      out of step; a burning beam can't be walked onto, a burning wall blocks sight like a wall.
- [ ] Some cottages (not all) have a fallen stretch of wall (stones on the boards): the party walks in through it as
      well as through the door.
- [ ] The four Ash-Kin groups: at the west gate, around the fountain, on the north lane, and before the churchyard gate
      (the Elite Marauder and the Volt-Caller); the churchyard can only be entered through that gate.
- [ ] East of the village: a stone wall with one gate on the road; behind it a fenced cemetery north of the chapel
      (headstones, crosses, graves, cypresses), old graves and dead trees south of it.
- [ ] The broken chapel (pale stone walls with breaches and rubble, a door on the road): a red carpet up the aisle, pews
      either side, the altar with two candelabras, headless statues in the corners; stairs by the east wall glow
      ("Down into the chapel crypt").
- [ ] Chapel Crypt: a dark hall with pillars and two pits; the Stone Colossus waits at the far end and starts the fight
      when the party comes close; the stairs behind the party don't glow during this.
- [ ] Killing the Colossus: "Campaign complete" window once; the stairs glow ("Up to the chapel"); taking them returns
      to the chapel stairs; enemies killed in the village stay dead, the rest stand where they were.
- [ ] A party wipe shows Defeat; Restart begins again at the Forest Road with fresh heroes; Main menu leaves the
      campaign.

### Saving and loading (campaign)
- [ ] The top-right corner shows a gear icon (tooltip "Menu"); clicking it opens a menu under it: Save game, Load game,
      Main menu in the campaign; only Main menu in Sandbox / Training Ground. Main menu still asks before leaving.
      The gear is hidden on the end screen.
- [ ] Save game lists Slot 1–3; Load game lists Quicksave and Slot 1–3, empty ones disabled; each filled slot shows the
      map and the time. Esc or Close shuts the window.
- [ ] Save to a slot while exploring, walk on, change gold / items (buy, loot), then Load it: the party is back where
      it was with the same HP, Mana, items and gold; the dead stay dead, drops and ground (water, oil, rubble, stone
      walls) are as they were, the vendor's stock too; the combat log says "Game saved".
- [ ] F5 quicksaves and F9 quickloads (also from the Defeat screen). F9 with no quicksave says so.
- [ ] Save during a fight on a hero's turn, after moving and casting: Load puts the fight back on that hero's turn with
      the turn order bar, the tokens and movement left, conditions (badges, Charged / Wet marks), walls and ground
      effects as they were; the enemies then act normally.
- [ ] F5 on an enemy's turn or while a reaction is asked says "Can't save now".
- [ ] Save on the Ruined Village after coming from the Forest Road, load it, then walk back to the Forest Road: it is
      as it was left (the dead, drops, Wren's stock), and the party arrives with its current HP and items.
- [ ] Main menu → Load game (disabled when there is no save) swaps the main buttons for a "Load game" list (no pop-up
      window): one button per slot with map and time, empty ones disabled, Back / Esc returns; a slot continues the
      campaign there; Restart
      after a loaded game begins again at the part the campaign was begun at.

## 9. AI behaviour (`--players-ai`, mainly `sandbox`)
- [ ] Boss: the Stone Colossus is a stone golem (glowing chest core and eyes, moss on the shoulders) about a cell wide,
      standing on its cell; it walks, raises and slams its fist on attacks (the hit lands on the slam), flashes red when
      hit, crumbles into rubble on death; its portrait is the golem's head; the Longsword sits at its east fist. It shows 100 HP, fights with both Kinetic and Matter
      spells (stone around it turns to rubble), and the crypt's walls, pillars and pits block as drawn.
- [ ] Stone Colossus Physical Resistance 3: a weapon or Stone Shard hit on it deals 3 less in the log and floating
      number (never below 0); Fire, Electric and other types deal full damage. Its unit sheet (right click) shows the
      Physical shield icon (a sword on a steel shield) with "3", then the Chemical vulnerability icon (a green drop on
      a cracked red shield) with a red "3"; units without any show no resistance row.
- [ ] Stone Colossus Chemical Vulnerability 3: an Acid Flask or Dissolve hit on it deals 3 more in the log and floating
      number (a Graze too: half the roll, then +3); the log line reads "takes 10 chemical (7 rolled, +3 Chemical
      Vulnerability)", and a Physical hit "(… rolled, −3 Physical Resistance)".
- [ ] Cryo Shell is a reaction now: the Emberwarden's action bar shows it among the reactions (not castable on its
      turn); with 2 cold and 1 Mana, an enemy's melee hit that +2 Defense would turn into a Graze or Miss asks "Cryo
      Shell?"; taking it logs "… gets +2 Defense against …'s attack" and the roll is judged again; a ranged attack or a
      natural 20 never asks.
- [ ] Hovering any icon on the unit sheet shows a tooltip on a solid background saying what it is: Health (HP and
      what 0 HP means), Defense (the hit / graze totals; the base too while Stoneskin or Corroded changes it), Stride,
      each attribute with what it does (Might: damage, healing, Kinetic; Finesse: attacks, Stride, Initiative;
      Intellect: spell attacks, Mana; Resilience: HP, thermal limit), and "Physical Resistance 3" / "Chemical
      Vulnerability 3" with what it does.
- [ ] While exploring (patrols moving), hovering an icon on an open unit sheet keeps its tooltip and never shows the
      board's "Walk N cells" behind the sheet.
- [ ] Attribute icons on the unit sheet: a row of four icons with values — steel warhammer (Might), green feather
      (Finesse), blue open book (Intellect), iron anvil with a spark (Resilience); crisp (no blur), on one line.
      Resistance icons (all 32×32 in
      `assets/placeholder/ui/resist_*.png`) read as their type: sword, flame, snowflake, bolt, green drop, sun.
- [ ] A `sandbox` fight reaches "Battle over … wins": no unit freezes on its turn (each AI turn ends within a few
      seconds) and none repeats a useless action every turn.
- [ ] Units usually spend all three tokens; melee units swing at the enemy they're likely to hit.
- [ ] Heroes use their schools: the Vanguard casts sometimes, the Stonewright uses Matter / Chemistry, the Arcwright
      mixes Sling shots with Spark / Arc Discharge / Searing Beam; a hurt ally near a healer gets healed.
- [ ] Setups get paid off (lightning on Charged or Wet groups, Detonate on Overheated, Crush on Heavy).
- [ ] An area spell catches an ally only when it hits several enemies; no caster stands in its own area.
- [ ] Units walk around burning cells when a similar route exists; heat goes to an enemy on oil; shooters step out of
      steam to fire.
- [ ] An AI caster out of Mana never casts with HP (no Corruption on enemies).

- [ ] Enemies keep swinging at standing heroes and hit a Downed one only when nobody else is in reach; AI heroes
      walk to a Downed ally and Stabilize / Administer it.

## 10. Content changes without code
- [ ] Changing a number in `content/units/*.tres` or an ability's damage shows up in the panel and previews on the next
      run.
- [ ] A broken value (damage `abc`, a spawn on a wall) prints a content or setup error naming the file, unit or cell.
      (Revert afterwards.)
