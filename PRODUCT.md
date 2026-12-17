# Product

<!-- impeccable:product-schema 1 -->

## Platform

adaptive

<!-- Unity portrait-locked mobile game shipping on iOS and Android with ONE shared custom UI language (not native per-OS UI). Recorded as `adaptive` per user choice; schema has no "shared custom mobile" value. -->

## Stack

Existing codebase: Unity (C#, uGUI/TextMeshPro, Input System). Runtime assembly `LaunchYourCar.Runtime`. Tuning data lives in ScriptableObjects/JSON.

## Users

Casual mobile players (teens to adults) playing short sessions (5–12 min, ~8–15 runs), on the go, portrait-locked, one thumb. Job: launch a car with good timing, chase distance records, and make quick upgrade/unlock decisions between runs.

## Product Purpose

"Launch Your Car" is a mobile 3D arcade vehicle launcher / stunt runner. Players fire rocket-powered toy cars from a toybox, glide, steer, boost and chain stunts, then spend coins on garage upgrades and 11 collectible vehicles across 3 biomes. No death or game over: every run yields progress. Success is a fast, satisfying retention loop.

## Positioning

A timing-based charge-gauge launch (3-tier coin multiplier up to x2.0) combined with a toybox vehicle collection, wrapped in a relaunch loop of at most 1–2 taps and 3 seconds from results to the next launch.

## Operating Context

Phone in portrait, one-handed. Loop: Garage → Charge (3.75 s) → Drive → Roll-out → Results → Launch Again. Sessions are interruptible. Ads are optional only (Extra Fuel in-run, 2x Coin on results); no forced ads.

## Capabilities and Constraints

- Portrait-locked, single-thumb controls; relaunch ≤ 2 taps / ≤ 3 s.
- 11 vehicles, 3 biomes (Sunny Valley, Red Canyon, Alpine Peaks), 5000 m+ Overdrive cycle, 9 milestones, 3 active mini-quests, prestige skill tree.
- Charge gauge tiers: x1.25 / x1.5 / x2.0 coin multiplier.
- Design numbers come from data assets, not hardcoded.
- Source specs: Docs/GDD_FullGame_v1.md, Docs/GDD_MVP.md, Docs/UI_Spec.md, Docs/GameFeel_Juice_Spec_v1.md, Docs/GDD_Prestige_SkillTree_v1.md.
- Docs are written in Turkish; player-facing language not yet confirmed (undecided).

## Brand Commitments

Existing art direction "Toybox Stunt Arcade" (Docs/ArtBible.md v2.0) and audio direction (Docs/AudioBible.md) are binding references; init does not expand them.

## Evidence on Hand

Concept images in Assets/Concepts/, docs in Docs/, QA report in Docs/QA_Audit_Report.md. No real player data, reviews, or store metrics are on hand; do not fabricate.

## Product Principles

1. Every run rewards the player; no punishing failure states.
2. Results to relaunch in as few taps and seconds as possible.
3. Skill expression comes from timing (charge gauge), not menus.
4. Meaningful spend choices: cheap upgrade now vs saving for a new vehicle.
5. Ads are always optional.

## Accessibility & Inclusion

None established yet. Mobile baseline: one-handed use, readable at phone size. Undecided: colorblind support (gauge uses green/gold/orange/red), localization.
