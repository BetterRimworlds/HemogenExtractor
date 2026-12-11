# RimWorld HemogenExtractor

![HemogenExtractor preview](HemogenExtractor/About/Preview.png)

HemogenExtractor adds a bedside **Blood IV Station** that links to a medical **Hospital Bed** (alongside a **Vitals Monitor**). While the colony's hemogen stockpile is below target, eligible colonists voluntarily lie down during recreation time, queue a vanilla **Extract hemogen pack** operation for a doctor to perform, and walk away with a **+10 mood boost for 3 days**.

## Features

- **Blood IV Station** (`Misc` architect tab)
  - Links to an adjacent medical **Hospital Bed**, just like a Vitals Monitor.
  - Requires **50 Steel**, **3 Industrial Components**, **Construction 6**, and **50W** of power.
  - Unlocked after researching **Hospital Bed**, **Vitals Monitor**, and **Deathrest**.
  - Donation controls stay hidden until the linked medical Hospital Bed also has a **Vitals Monitor**.
- **Colony Hemogen Quota (1–250)**
  - Use the **Hemogen** slider gizmo on either the Blood IV Station or its linked Hospital Bed to set your target pack count (`1` to `250`, default `10`).
  - Counts both stockpiled packs and freshly extracted packs waiting to be hauled, plus donations currently in progress.
  - If multiple stations are active on a map, the highest target setting wins.
- **Doctor-Performed Extractions & Medical Training**
  - When a donor lies down, the mod schedules RimWorld's vanilla **Extract hemogen pack** operation (`workSkillLearnFactor = 2`, no anesthesia, no medicine required).
  - Requires another capable, non-downed doctor on the map (colonist, slave, or paramedic mechanoid with **Doctor** work enabled).
  - **Prefer least-skilled doctors** (enabled by default, toggleable in Mod Settings): starts by restricting the bill to your lowest-skill awake doctor so rookies safely farm Medicine XP, and progressively widens the allowed skill range if they're busy. Disable in Mod Settings for maximum performance.
  - If the donor is interrupted or a raid begins before extraction, the queued operation is automatically cleaned up.
- **Smart Donor Eligibility**
  - **Eligible:** Adult colonists and slaves (including **injured** colonists without significant blood loss — giving them a nice **+10** mood lift — and colonists with **toxic buildup**).
  - **Automatically excluded:**
    - **Sanguophages** and any **hemogenic** or **deathresting** colonists
    - **Pregnant** colonists
    - **Sick** colonists with active infections or viral/immunizable diseases (flu, plague, malaria, wound infection, etc.)
    - Colonists who already have too much blood loss (stays safely below life-threatening extreme blood loss) or already have an extraction scheduled
- **Automatic Raid Pause**
  - Voluntary donations automatically pause whenever there is an active hostile threat on the map (ignoring dormant mechanoid clusters).
  - Donors waiting in bed immediately stand up and cancel their queued operation when a raid starts so they can defend the colony.
- **Manual Override**
  - Right-click any ready Hospital Bed with an eligible colonist selected to order **Donate blood** directly (ignores the colony quota).

## Mod Settings

Open **Options → Mod Settings → HemogenExtractor**:

- **Prefer least-skilled doctors for blood donations** *(default: on)* — Restricts recreational extractions to your lowest-skill doctors first, widening over time if they are busy. Turning this off skips doctor-skill scans and periodic fallback checks for slightly better performance.

## Requirements

- RimWorld **1.7**
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- **Biotech**

Package ID: `HopeSeekr.BetterRimworlds.HemogenExtractor`

## Building

Requires the [.NET SDK](https://dotnet.microsoft.com/) and RimWorld game assemblies under `/rimworld/<version>/`. Assemblies are compiled per version, then the mod folder is synced into each RimWorld Mods directory.

```bash
./build.sh
```

## Latest Changes

#### Version 1.0.0

* **[2026-12-11 09:16:40 -05]** Translated into many different languages.
* **[2026-12-11 09:07:43 -05]** Hemogen Extractor v0.9.0.
* **[2026-12-11 09:03:04 -05]** Initial Better Rimworlds mod.

You can also read the full [CHANGELOG.md](CHANGELOG.md).

## License

**CC-BY-ND-4.0**
Creative Commons NoDerivations v4.0: Please see the [license file](LICENSE.md) for more information.

**YOU MAY FORK THIS PROJECT.**

**YOU MAY NOT PUBLISH ANY DERIVATION of this project to either your own website or a third-party host.**

**YOU MAY NOT PUBLISH ANY DERIVATION ON STEAM WORKSHOP WITHOUT EXPLICIT APPROVAL.**

## Contributors

[Theodore R. Smith](https://github.com/hopeseekr/) <hopeseekr@gmail.com>  
GPG Fingerprint: D8EA 6E4D 5952 159D 7759  2BB4 EEB6 CE72 F441 EC41  
WhatsApp / Signal: +1 832-303-9477
