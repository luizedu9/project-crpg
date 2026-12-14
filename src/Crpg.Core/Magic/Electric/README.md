# src/Crpg.Core/Magic/Electric

Electric school: Charged, Draw costs, lightning and electrified ground.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §9.7, §14.

| File | What |
|---|---|
| `ChargedWeapon.cs` | The Electric Wand's cost (Rulebook §8): one Charged from the user, else the nearest Charged unit in reach. |
| `ChargeCost.cs` | Draw N Charged + mana |
| `Electricity.cs` | electrified cells, orb strikes |
| `Lightning.cs` | conduction rules shared by execution and previews |
| `JoltEffect.cs` | reaction: shock an enemy walking into melee reach, making it Charged |
| `ElectrifyEffect.cs` | electrify area + connected water |
| `BallLightningEffect.cs` | orb that strikes over rounds |
| `CapacitorEffect.cs` | Capacitor: a stack per charge drawn |
| `Capacitor.cs` | stored charge: bonus dice on the next Electric damage |
