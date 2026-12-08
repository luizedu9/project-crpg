# src/Crpg.Core/Magic/Electric

Electric school: Charged, Draw costs, lightning and electrified ground.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §9.7, §14.

| File | What |
|---|---|
| `ChargeCost.cs` | Draw N Charged + mana |
| `ChargeField.cs` | Magnetic Aura pulses |
| `Electricity.cs` | electrified cells, orb strikes |
| `Lightning.cs` | conduction rules shared by execution and previews |
| `JoltEffect.cs` | reaction: cancel a melee attack, shock the attacker |
| `ArcStepEffect.cs` | teleport beside a Charged target |
| `ElectrifyEffect.cs` | electrify area + connected water |
| `BallLightningEffect.cs` | orb that strikes over rounds |
