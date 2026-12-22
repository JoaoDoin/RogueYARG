# RogueYARG

**RogueYARG** is an external **BepInEx 5 + HarmonyX** plugin for **YARG (Yet Another Rhythm Game)** that adds a roguelite **Tour Mode** campaign without modifying or recompiling YARG's source code.

Build a run across escalating sets from your own local song library, earn **Tour Cash (`$`)** based on your performance, buy and stack **Effect Pedals** and **Consumables**, survive **Boss Songs**, and chase high-scoring builds.

> *Resumo em Português (BR) disponível no final deste documento.*

---

## Features

- **Roguelite Tour Campaign:** Choose between **12, 15, 18, or 21 songs** (4, 5, 6, or 7 sets of 3 songs; default is **15 songs**). Song difficulty scales up progressively each set from your local library without repeating songs in a run. Options exceeding your installed library size are automatically locked.
- **Song Draft with Media Previews:** Pick 1 of 3 random songs before each stage, complete with aspect-correct **album covers** and **audio previews**.
- **Tour Cash (`$`) Economy & Show Payout Receipt:** Every cleared song pays out a Balatro-inspired itemized receipt:
  - **Stage Base Cash:** `$150 + $50 × Set`
  - **Performance Bonus:** `round((effectivePPN / 10) × Stars)` where `PPN = Score / TotalNotes` (soft-capped at 50% gain above `500` PPN so short/long charts and different difficulties stay balanced while score builds still boost income).
  - **Milestones:** Gold Stars (`+$75`), Full Combo (`+$100`), Boss Defeated (`+$250`).
  - **Tour Interest:** `+$20` per `$100` saved in your wallet (`20%`), capped at `$120` (or `$240` with **Record Label Deal**).
  - **Economy Pedals:** Dedicated line showing bonus cash earned from economy pedals.
- **Pedal Shop & Sale System:** Buy, sell (`50%` refund), replace when slots are full, or reroll (`$100 + $75 × rerolls`). **One random offer per shop is 25% OFF.**
- **27 Pedals & Consumables:** **22 passive pedals** (5 passive slots) and **5 consumables** (2 consumable slots), with floating **Balatro-style tooltips** on both mouse hover and guitar/controller navigation in the Shop and Song Draft.
- **8 Boss Songs:** The final song of every set applies a gameplay/visual modifier and a clear goal (Stars, Max Combo, Accuracy, or Dual Goal). Headliner Grand Finale is always the final set boss.
- **Balanced Solo Star Power:** Solo **Unison Phrases** are disabled during Tour Mode so every SP phrase grants a consistent **+25%** regardless of whether a chart is full-band or guitar-only. (Standard YARG Quickplay is untouched.)
- **GH3 PS2-Style Auto Strumming:** Optional toggle in Tour Settings for controller/keyboard players. Pressing a fret automatically strums without using `All Taps`, preserving real HOPOs, Taps, pull-offs, chord timing, and pedal synergies.
- **Anti-Cheese Safeguards:** Restart and Practice are hidden/blocked in the Pause Menu during Tour Mode, and leaving mid-song (`Back to Library`) shows a confirmation popup warning of `GAME OVER`.
- **Full Guitar/Controller & Bilingual UI:** Navigate every menu with a 5-fret guitar or mouse. Automatically supports **English** and **Português (BR)**.
- **Live Gameplay HUD & Run History:** Non-intrusive HUD below the scoreboard showing set progress, real-time Boss goals, wallet cash, and full names of all active pedals/consumables (one per line). Completed and failed runs are saved to local history.

---

## Controls

| Action | Guitar / Controller | Keyboard / Mouse |
|---|---|---|
| Move / Navigate | Strum Up / Down, Left / Right | Arrow Keys / Mouse |
| Confirm / Buy / Sell / Play | Green | Click / Enter |
| Back / Cancel | Red | Esc / Click |
| Reroll (Shop) / Inspect Pedal (Draft) / History (Setup) | Yellow | Click |
| Toggle Pedalboard (Shop) / Pre-Song Consumable (Draft) / Settings (Setup) | Blue | Click |
| Abandon Tour (Confirmation Popup) | Orange | Button / Esc to cancel |
| Fallback Open/Close Tour Menu (Main Menu) | — | `F9` (configurable) |

---

## Pedals & Consumables Catalog

### Passive Pedals (22)

| Rarity | Price | Pedal | Effect |
|---|---|---|---|
| Common | `$300` | **Green Overdrive** | +25 bonus points per Green note hit. |
| Common | `$300` | **Red Fuzz** | +25 bonus points per Red note hit. |
| Common | `$300` | **Yellow Wah** | +25 bonus points per Yellow note hit. |
| Common | `$300` | **Blue Chorus** | +30 bonus points per Blue note hit. |
| Common | `$300` | **Orange Distortion** | +35 bonus points per Orange note hit. |
| Common | `$300` | **Mercy Buffer** | Reduces Rock Meter loss from misses by 25%. |
| Common | `$300` | **Merch Booth** | +$1 per 10 notes hit during a song (max +$150/song). |
| Rare | `$550` | **SP Turbo Charger** | +35% Star Power gained from SP phrases and whammy. |
| Rare | `$550` | **Extended SP Delay** | Star Power drains 25% slower while active. |
| Rare | `$550` | **HOPO Shredder** | +40 bonus points per HOPO or Tap note hit. |
| Rare | `$550` | **Chord Harmonizer** | +50 bonus points per chord hit. |
| Rare | `$550` | **Sustain Reverb** | +50% bonus points from holding sustains. |
| Rare | `$550` | **Star Magnet** | Counts +1.0 virtual star in Performance cash payouts when clearing with 4★+. |
| Rare | `$550` | **VIP Backstage Pass** | +$150 at 95%+ accuracy, or +$250 on Full Combo. |
| Rare | `$550` | **Crowdsurfing Tip Jar** | +$65 every time you activate Star Power during a song. |
| Rare | `$550` | **Record Label Deal** | Doubles interest cap (`$120` → `$240`) and reduces Shop Reroll cost by 25%. |
| Epic | `$950` | **6x Stack Amp** | Increases max combo multiplier by +1x (up to 5x, 10x in SP). |
| Epic | `$950` | **SP Vital Compressor** | Continuously heals Rock Meter while Star Power is active. |
| Epic | `$950` | **Glass Cannon** | +40% all score earned, but misses drain +50% more Rock Meter. |
| Epic | `$950` | **Boss Slayer** | +30% score and +20% Star Power gain during Boss Songs. |
| Epic | `$950` | **Streak Accelerator** | Combo multiplier levels up every 7 notes instead of 10. |
| Epic | `$950` | **Sellout Headliner** | +2% total score for every `$100` in your wallet (max +40% at `$2,000`). |

### Consumables (5)

| Rarity | Price | Trigger | Consumable | Effect |
|---|---|---|---|---|
| Common | `$250` | Auto | **Emergency Amp** | Restores +40% Rock Meter once when dropping below 25%. |
| Rare | `$400` | Auto | **Combo Shield** | Absorbs up to 5 combo breaks in one song without losing combo or Rock Meter. |
| Rare | `$400` | Pre-Song | **Overcharge Battery** | Start the next song with 100% Star Power ready. |
| Epic | `$600` | Pre-Song (Boss) | **Noise Gate** | Neutralizes the Boss gameplay/visual modifier for that song. |
| Epic | `$700` | Auto | **Second Chance Encore** | Prevents Game Over once on failure, letting you retry the song. |

---

## Boss Songs (8)

| Boss | Modifier | Goal |
|---|---|---|
| **Turbo Encore** | Song speed set to `1.10x` | `3.5★` (Set 1) / `4.0★` (Set 2+) |
| **Stage Blackout** | Upper half of the highway is blacked out | `3.5★` |
| **All-Strum Gauntlet** | All notes become Strums | `60` Max Combo (Set 1) / `90` (Set 2+) |
| **Accelerando** | Speed ramps from `1.00x` to `1.18x` | `85%` Accuracy |
| **Spotlight Fade** | Notes disappear shortly before the strikeline | `82%` Accuracy |
| **Chaos Fretboard** | Note lanes are shuffled (`Note Shuffle`) | `4.0★` |
| **Hostile Crowd** | Misses drain `1.75x` more Rock Meter | `4.5★` |
| **Headliner Grand Finale** | `1.12x` speed + Upper Blackout + `1.5x` drain | `4.5★` & `88%` Accuracy |

---

## Requirements & Installation

### Requirements
- **YARG** (official Unity Mono x64 build; tested on Unity `6000.3.5f2`).
- **BepInEx 5 (x64)** installed in your YARG installation folder.
- At least **12 songs** installed in your YARG library (supports 5-Fret Guitar, Bass, Rhythm, Coop Guitar, and Keys).

### Installation
1. Download `RogueYARG.dll` from the latest [GitHub Release](https://github.com/JoaoDoin/RogueYARG/releases).
2. Ensure **BepInEx 5 (x64)** is installed inside your YARG folder (the folder containing `YARG.exe`).
3. Copy `RogueYARG.dll` to:
   ```text
   <YARG Install Folder>/BepInEx/plugins/RogueYARG/RogueYARG.dll
   ```
4. Launch YARG and select **TOUR MODE** right below **Quickplay** (or press `F9` on the Main Menu).

> **Tip:** If you are upgrading from an older development build (`YargTourMode.dll`), delete `BepInEx/plugins/YargTourMode/` first to avoid loading duplicates.

---

## Configuration & Saves

After launching once, BepInEx generates:
- **Config:** `BepInEx/config/com.yargtourmode.plugin.cfg`
  - `[Run]` `TourSongsCount` (`12`, `15`, `18`, `21`) — applies to future runs only.
  - `[Gameplay]` `AutoStrumming` (`false` by default) — GH3 PS2-style auto strumming for keyboard/gamepad.
  - `[Economy]` `ShopOffersCount` (`4`), `BaseRerollCashCost` (`100`).
  - `[UI]` `ToggleMenuKey` (`F9`).
  - `[Debug]` `VerboseLogs` (`false`), `DevMode` (`false`), `DevStartingCash` (`99999`).
- **Saves:** `BepInEx/config/YargTourMode/active_run.json` and `run_history.json` (the original plugin GUID `com.yargtourmode.plugin` is kept for compatibility).

---

## Building from Source

Requires the **.NET 8 SDK** (or newer) and a local YARG + BepInEx 5 installation for compile-time references.

1. Create a local `Directory.Build.user.props` in the repository root (gitignored):
   ```xml
   <Project>
     <PropertyGroup>
       <YargInstallDir>C:\Path\To\Your\YARG\installation</YargInstallDir>
     </PropertyGroup>
   </Project>
   ```
   *(Alternatively, pass `-p:YargInstallDir="C:\Path\To\Your\YARG\installation"` to `dotnet build`.)*
2. Build and deploy `RogueYARG.dll`:
   ```powershell
   dotnet build src\YargTourMode\YargTourMode.csproj -c Release
   ```
3. Run the unit test suite (`63` tests — no YARG runtime required):
   ```powershell
   dotnet test tests\YargTourMode.Tests\YargTourMode.Tests.csproj -c Debug
   ```

---

## Português (BR) — Resumo

**RogueYARG** é um plugin externo (**BepInEx 5 + HarmonyX**) para o **YARG** que adiciona um modo campanha roguelite (**Modo Tour**) sem precisar recompilar o código-fonte do jogo.

- **Instalação:** Coloque `RogueYARG.dll` (da aba [Releases](https://github.com/JoaoDoin/RogueYARG/releases)) em `<pasta do YARG>/BepInEx/plugins/RogueYARG/RogueYARG.dll` (requer **BepInEx 5 x64** e ao menos **12 músicas** instaladas).
- **Como funciona:** Escolha a duração da run (**12, 15, 18 ou 21 músicas** em Configurações; padrão **15**). A cada palco, escolha 1 de 3 músicas (com capa e preview de áudio). Ao vencer, um **Recibo de Cachê** paga `$` conforme o cachê base do set, **Performance (`PPN × Estrelas`)**, marcos (Gold, FC, Boss), **juros de 20%** sobre o saldo guardado e pedais econômicos.
- **Loja e Pedais:** São **22 pedais passivos** + **5 consumíveis** + **8 Boss Songs**, com 1 oferta em **promoção (-25%)** por loja e **tooltips flutuantes** tanto no mouse quanto na guitarra (`[BLUE]` na Loja / `[YELLOW]` no Draft).
- **Controles:** Verde confirma, Vermelho volta/cancela, Amarelo faz Reroll/inspeciona, Azul alterna Pedalboard/consumível pré-música, Laranja abandona a tour (com popup de confirmação). `Restart` e `Practice` ficam desabilitados na pausa durante a tour, e `Back to Library` exige confirmação.
- **Auto Strumming:** Opção estilo **Guitar Hero 3 de PS2** nas Configurações do Tour para teclado/controle, sem usar `All Taps` (preserva HOPOs, Taps e sinergias de pedais).
- **Star Power balanceado:** Unison Phrases solo ficam desativadas no Tour Mode para que toda frase de SP renda exatamente **+25%** (antes de pedais) tanto em charts *full-band* quanto *guitar-only*.
