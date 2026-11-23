# game/UI

**Purpose:** Battle HUD: action bar, hover tooltip, portrait turn order bar, unit info popup, combat log, end screen.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Units`, `Crpg.Core.Magic`, `Crpg.Core.Dice`, `game/Presentation/Events` (`IEventPresenter`), Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Layout with containers/anchors (no absolute positions). UI → controller via signals.
Shows values computed by Core; never computes rules. Event-driven widgets update from events, not Core state.

## Files

### `Hud.cs` — `partial class Hud : CanvasLayer` (scene `Hud.tscn`)
- `[Export] ActionBar ActionBar`, `TargetTooltip Tooltip`, `TurnOrderBar TurnOrderBar`, `UnitPanel UnitPanel`, `CombatLog CombatLog`,
  `EndScreen EndScreen`, `InventoryPanel Inventory`, `DiceTray DiceTray`
- `void Initialize(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, Texture2D?> portraits)` — name/stat lookups; portraits go to the turn order bar.
- `void OnBattleEvent(IBattleEvent battleEvent)` — subscribe to `EventPlayer.EventStarting`; feeds turn order bar, dice tray and log.
- `void RefreshUnitInfo()` — refreshes the unit popup of the hovered portrait (call after presenting).
- Hovering a turn-order portrait shows `UnitPanel` just below it (clamped to the screen); leaving hides it.
- `void ShowResult(bool victory, int round)` — disables controls, shows the end screen.

### `ActionBar.cs` — `partial class ActionBar : PanelContainer` (scene `ActionBar.tscn`)
**Click only** (MAGIC_SPEC §9): no number keys; Space stays the End Turn shortcut.
- Signals: `AbilitySelected(int index)` (index into `Unit.Abilities`), `InventoryPressed()` (bag button; same as I), `EndTurnPressed()`
- `[Export] HBoxContainer AbilityButtons`, `[Export] HBoxContainer Status`, `[Export] Button InventoryButton`, `[Export] Button EndTurnButton`;
  status icons `UnarmedIcon` (fist, in the weapon spot), `ActionReadyIcon` / `ActionSpentIcon` (green / black ball),
  `BonusReadyIcon` / `BonusSpentIcon` (orange / black triangle), `ReactionReadyIcon` / `ReactionSpentIcon` (violet / black diamond), `MoveIcon` (feet), `ManaIcon` (drop), `KineticIcon`
  (spark), `ThermalColdIcon` / `ThermalNeutralIcon` / `ThermalHotIcon` (thermometer with ice / plain / with fire) — `assets/placeholder/ui/`
- `void ShowTurn(TurnStatus status, IReadOnlyList<ActionGroup> groups)` — status: the right-hand weapon's icon (64 px; the fist when unarmed), then two
  stacked rows: action ball · bonus triangle · reaction diamond · feet `0/6`, and mana `10/10` · kinetic `5/10` · thermometer `0/6`, `+1/6`, `-1/6` (value against the limit on its side; each with a tooltip); then one titled column per non-empty group
  (Weapon | Kinetic | Thermal); `void SetSelected(int? index)`, `void SetInteractive(bool interactive)` (false hides the
  whole bar: AI turns, while presenting, end of battle). Before End Turn, a bag icon button opens the inventory (`assets/placeholder/ui/inventory.png`); End Turn is an hourglass
  icon button (`assets/placeholder/ui/end_turn.png`).
- `sealed record TurnStatus(Texture2D? WeaponIcon, string WeaponTooltip, int Actions, int BonusActions, bool HasReaction, int MovePoints, int Speed, ResourcePool Mana, ResourcePool Kinetic, ResourcePool Thermal)`
- `sealed record ActionGroup(string Title, IReadOnlyList<ActionButton> Actions)`
- `sealed record ActionButton(int AbilityIndex, string Label, string Detail, bool Enabled, string Tooltip, Texture2D? Icon = null)` — `Detail` is
  the damage/range line or the cost that would be paid now ("4 kin", "2 mana"); a disabled button's `Tooltip` says why.
  Buttons are square icons (pixel-art scaled with nearest filtering; the name as text when `Icon` is null); the tooltip
  starts with `Label · Detail`.

### `TargetTooltip.cs` — `partial class TargetTooltip : PanelContainer` (scene `TargetTooltip.tscn`)
Follows the mouse; ignores mouse input.
- `[Export] Label TextLabel`, `[Export] Vector2 MouseOffset`
- `void ShowText(string text)` (empty hides), `void HideText()`

### `TurnOrderBar.cs` — `partial class TurnOrderBar : PanelContainer` (scene `TurnOrderBar.tscn`)
Initiative order as `TurnPortrait`s: ally frames blue, enemy frames red, the acting unit's frame gold and `ActiveScale` larger.
- `[Export] HBoxContainer Row`, `Color PlayerColor`, `Color EnemyColor`, `Color ActiveColor`, `float PortraitSize` (48), `float ActiveScale` (1.25)
- `event Action<UnitId?, Control?> PortraitHovered` — the hovered unit and its portrait; `(null, null)` on leave (also when the hovered unit is defeated).
- `void Initialize(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, Texture2D?> portraits)`
- `void OnBattleEvent(IBattleEvent battleEvent)` — builds on `BattleStarted`, highlights on `TurnStarted`, HP from `DamageDealt` / `UnitHealed`
  (`HpAfter`), reaction dot off on `OpportunityAttackMade` (attacker) and on again at its `TurnStarted`, removes on `UnitDefeated`. Hidden until `BattleStarted` (no empty bar while initiative is rolled) and once no entries are left.

### `TurnPortrait.cs` — `partial class TurnPortrait : PanelContainer` (code-only)
- `static TurnPortrait Create(UnitId id, string name, Texture2D? picture, int hp, int maxHp, Color factionColor)` — picture in a
  faction-colored frame, `hp/max` below; no picture → the name's initials on a dark faction-tinted square.
- `UnitId Id`, `void SetHealth(int hp)`, `void SetReaction(bool ready)` (dot beside the HP: violet ready, dark spent), `void SetActive(bool active, float side, Color activeColor)` (picture size; gold, thicker frame when active).

### `UnitPanel.cs` — `partial class UnitPanel : PanelContainer` (scene `UnitPanel.tscn`)
The full unit info, shown by `Hud` as a popup under a hovered turn-order portrait; ignores the mouse.
- `[Export] Label Stats`, `[Export] VBoxContainer Bars` (three `ResourceBar`s created in `_Ready`)
- `void ShowUnit(Unit? unit, bool isActive = false)` — name, faction, HP, AC (melee / ranged), speed, mass, attributes, move / action / bonus action left (acting unit only), reaction ready or spent, weapon, conditions; Mana (hidden when max 0),
  Kinetic and Thermal bars; null hides.

### `ResourceBar.cs` — `partial class ResourceBar : Control` (code-only)
- `void SetPool(string title, ResourcePool pool, Color fill)` — label, bar and number; a pool spanning zero (thermal) is
  centered: cold blue to the left, heat red to the right.

### `CombatLog.cs` — `partial class CombatLog : PanelContainer` (scene `CombatLog.tscn`)
- `[Export] RichTextLabel Lines`, `[Export] int MaxLines`
- `void Append(string line)` — plain text; trims oldest lines.

### `CombatLogText.cs` — static class `CombatLogText`
- `string? Describe(IBattleEvent battleEvent, IReadOnlyBattleState state)` — one line per event (`d20 11 + 3 = 14 vs AC 13 (11 + 2 ranged): hit`;
  spells: `Archer casts Fire Bolt`, `d20 14 vs AC 12: hit`, `Archer spends 2 mana`, `Goblin +2 heat (thermal +2)`, `Archer cools by 2 (thermal -2)`, `Goblin is pushed 1 cell, hits an obstacle`);
  conditions: `Goblin's body overloads (thermal +5 → 0)`, `Goblin is Overheated for 2 turns (…)`, `Goblin is no longer Overheated`;
  items: `Archer equips Dagger`, `Archer loads Fire Arrow`, `Archer puts away Shortbow`, `  Fire Arrow (9 left)`,
  `  Fighter's Lance is gone`; `Goblin makes an opportunity attack on Archer`;
  null for `TurnEnded` and for walking gains / turn-end decay / round-end ambient changes.

### `DiceTray.cs` — `partial class DiceTray : Control, IEventPresenter<DiceRolled>` (node `Root/DiceTray` in `Hud.tscn`)
The dice HUD, screen center. Presents each `DiceRolled` as a `DiceCard` — tumble `RollSeconds`, land, hold `HoldSeconds` —
and the event player waits (the board pauses). Cards of one action line up left to right (to hit → damage); the row clears
when an action starts (`AbilityUsed`, `ItemUsed`, `UnitMoved`, `TurnStarted`, equip/unequip, battle start/end) or fades
`LingerSeconds` after the last card. Space during the tumble skips to the result (input consumed). `Advance`:
`Automatic` (default) — moves on after `HoldSeconds`; `WaitForKey` — each landed card shows "Space ▸" and waits for Space.
Headless runs never wait for a key.
- `[Export] DiceAdvance Advance`, `[Export] double RollSeconds` (0.6), `HoldSeconds` (0.8), `LingerSeconds` (1.2); `[Export] int HiddenPurposes` (flags, bit =
  `RollPurpose`); `[Export] Dictionary<int, Texture2D> DieTextures` (die art by sides; missing → placeholder shape)
- `void Initialize(IReadOnlyBattleState state)`, `bool Shows(RollPurpose)`, `void OnBattleEvent(IBattleEvent)`, `Task PresentAsync(DiceRolled)`

### `DiceCard.cs` — `partial class DiceCard : PanelContainer` (code-only)
- `static DiceCard Create(DiceRolled roll, string subtitle, Func<int, Texture2D?> textureFor)` — title, subtitle, one `DieView`
  per die, then modifier + total and the verdict (hidden until landed).
- `void StartRolling()`, `void Land()` — natural 20 gold, natural 1 red; HIT green, MISS red, CRITICAL! gold.
- `void ShowHint(string)` / `void HideHint()` — small line under the card ("Space ▸").

### `DiceAdvance.cs` — `enum DiceAdvance` — `Automatic`, `WaitForKey`.

### `DieView.cs` — `partial class DieView : Control` (code-only)
- `static DieView Create(DieResult die, Texture2D? texture)`, `void StartRolling()` (random faces + wobble), `void Land()` (bounce),
  `void SetHighlight(Color)`. Placeholder shapes: d4 triangle, d6 square, d8 diamond (with a middle facet line), d10 kite, d12 pentagon, d20 hexagon (inner triangle),
  others octagon; a texture replaces the shape (the number is drawn on top).

### `DiceRollText.cs` — static class `DiceRollText`
- `Title(DiceRolled)` (`Initiative`, `Against AC 14`, `Damage (fire)`, `Collision damage`, `Overload damage`, `Healing`, `Mana`),
  `Subtitle(DiceRolled, Func<UnitId, string> name)` (`Archer → Goblin`), `Modifier(int)` (`+3`, `−1`, empty), `Total(int)` (`= 14`),
  `Outcome(RollCheck?)` (`CRITICAL!`, `HIT`, `MISS`, empty).

### `EndScreen.cs` — `partial class EndScreen : Control` (scene `EndScreen.tscn`)
- Signal: `RestartRequested()`
- `[Export] Label TitleLabel`, `Label DetailLabel`, `Button RestartButton`
- `void ShowResult(bool victory, int round)` — full-screen dimmed overlay; blocks board input.

### `InventoryPanel.cs` — `partial class InventoryPanel : PanelContainer` (scene `InventoryPanel.tscn`)
The acting hero's inventory (spec §3.12), opened with I during the player's own turn only.
- Signals: `ItemSelected(string itemId)` (equip a bag item), `ItemUsed(string itemId)` (double-click on a consumable),
  `SlotSelected(int slot)` (put away; an `EquipmentSlot`),
  `CloseRequested()`
- `[Export] Label TitleLabel`, `HBoxContainer Content`, `Button CloseButton`; `bool IsOpen`
- `void ShowInventory(Unit unit, Func<string, Texture2D?> spriteFor)` — left: body slots as a figure (Head, Neck,
  Ring 1, Chest, Ring 2, Hands, Feet; empty for now), then Right hand, Left hand ("blocked" under a two-handed weapon)
  and Ammunition; right: the bag with icons and quantities. Item tooltips; hovering a bag item tints the slots it fits.
  `void Close()`

### `TooltipText.cs` — static class `TooltipText`
- `ForAbility(AbilityDefinition)` — `Throw: ranged 2–6, 1d6 + Might (thrown, weapon lost)`.
- `ForUnit(Unit)` (with AC breakdown, attributes, thermal and conditions), `ForArmor(Unit)` (`AC 12 (melee 13 · ranged 14)`),
  `ForAttributes(Unit)` (`MIG 3 · FIN 3 · INT 0 · RES 2`), `ForConditions(Unit)` (`Overheated (2 turns): …`), `ForThermal(int)`, `ForMove(int cost, int remaining)`,
  `ForAttack(Unit target, AbilityPreview, string onHit = "")` (hit chance or "No roll", damage, spell cost, target thermal,
  ammunition on-hit line), `ForWeapon(Unit)` (`Shortbow · Arrow ×20`), `ForAmmunition(Unit)`,
  `ForOnHit(AmmunitionDefinition?, Unit target)` (`On hit: thermal +3 (overload!)`), `ForItem(ItemDefinition, int quantity)`,
  `ForSlot(EquipmentSlot)`, `ForOpportunityAttacks(IEnumerable<Unit>)` (`Provokes an opportunity attack from Goblin`),
  `ForReason(ValidationReason)` (throws on unknown values; "Not enough resources", "No ammunition", …).
- Spells: `ForSpell(AbilityDefinition)` (full description with school, delivery and consequence; `ForAbility` delegates
  to it), `ForCost(CostPlan)` ("2 mana", "4 kin + 1 mana", or the refusal), `ForCostOptions(EnergyCost)` ("2 mana",
  "4 kinetic and 1 mana"), `ForConsequence(SpellDefinition)` ("Afterwards: your thermal −2 …"), `ForPoolChange(PoolChange)`.

## Notes
- Ability/End Turn/inventory buttons use `FocusMode = None` so Space always means End Turn.
- Inside a `Control`, `TooltipText` means the control's own property — write `Crpg.Game.UI.TooltipText` there.
- Layout: turn order portraits top-center (unit popup under the hovered one), log right, action bar bottom-center, dice tray center, end screen on top.
- `CombatLogText` returns null for `DiceRolled` (the outcome lines already carry the numbers).
