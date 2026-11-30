# Layers: project instructions for Claude Code

Layers is a 2D satisfying incremental game made in Unity 6 (2D URP template). The player is a maintenance worker scraping wallpaper off the walls of an endless hotel. The wall fills almost the whole screen, and the player scrapes by holding left click and dragging.

The design lives in the Google Doc "Layers: Game Design Document":
https://docs.google.com/document/d/1NuBl9plgqVWIDs780AFFftmxyx-8mauydZBeZBL9lrw/edit

## Follow the design, don't extend it

- Build what the design doc and the current task describe. Do not add features, systems, or mechanics that were not asked for.
- Items in the doc marked "draft" or "Discussed, not confirmed" are not approved. Ask before building them.
- Items under "Dropped ideas" must not be built.
- If something in the design is unclear or seems to conflict, ask instead of guessing.

## Use Unity's tools, not only code

Code is for game logic. Use Unity's built-in tools wherever they are the better fit:

- **Data and tuning:** ScriptableObjects for anything a designer would tweak (materials, rarity tiers, upgrades, scraper variations, shift settings, prices).
- **Reusable objects:** Prefabs and prefab variants, not objects built entirely in code at runtime.
- **Visual effects:** Particle System (or VFX Graph if needed) for dust, paper bits, explosions, coins. Not hand-coded particle logic.
- **Animation:** Animator, Animation clips, or Timeline for animated UI and objects, where they fit.
- **UI:** build layouts in the editor (uGUI or UI Toolkit); code only binds data and handles events.
- **Audio:** AudioSources routed through an Audio Mixer, so volumes are adjusted in the mixer.
- **Input:** the Input System package with an Input Actions asset, not hard-coded keys or mouse buttons.
- **Lighting and post-processing:** URP 2D lights and Volume overrides, adjusted in the editor.

When a task needs editor setup (creating assets, wiring references, building a prefab, setting up a scene), either:
1. write an Editor script or menu item that creates or sets it up, or
2. give clear step-by-step instructions for doing it in the editor.

Never hand-edit `.unity`, `.prefab`, `.asset`, or `.meta` YAML files.

## Every value is easy to change

- No magic numbers in gameplay code. Damage, HP, delays, chances, multipliers, prices, timers and durations all live in ScriptableObjects or serialized fields.
- Use `[SerializeField] private` fields instead of public fields. Add `[Tooltip]`, and `[Range]` or `[Min]` where they make sense, so values are clear in the Inspector.
- Keep related tuning values together in one asset (for example a ShiftSettings asset), so balancing doesn't mean hunting through many objects.
- Values should be adjustable during Play mode for quick tuning where practical.

## Modular and scalable

- **Adding content should not need new code.** A new wall material, rarity tier, scraper variation, or upgrade should be a new ScriptableObject asset, not a code change.
- **Upgrades are data.** An upgrade is an asset that describes its cost, levels, and effect. Effects are small reusable pieces (for example "add damage", "multiply shift length", "chance-based trigger"), so new upgrades combine existing effects.
- **One job per component.** Keep scraping, wall HP, money, the shift timer, upgrades, saving, audio and UI in separate components.
- **Loose coupling.** Systems talk through events (C# events, UnityEvents, or ScriptableObject event channels), not by reaching into each other. Keep singletons to a minimum.
- **Separate logic from presentation.** Gameplay state (wall HP, money, upgrade levels) must not depend on visuals, so effects, art and UI can change without breaking logic.
- **Plan for prestige from the start.** Keep run progress (money, normal upgrades, scraper upgrades, wall progress) separate from permanent progress (Renovation Tokens and Renovation upgrades), so a reset is simple and safe.
- **Plan for saving from the start.** Keep game state in plain serializable data classes.

## Code style

- C#, with namespaces and a clear folder structure (for example `Scripts/Core`, `Scripts/Walls`, `Scripts/Scraper`, `Scripts/Upgrades`, `Scripts/UI`, and `Data/` for ScriptableObject assets).
- Clear names; short comments only where the reason isn't obvious.
- Avoid allocations and expensive calls in `Update` during scraping, since it runs every frame while dragging.

## Working process

- Work in small steps that can be tested in Play mode. After each step, say what to test and what to look for.
- Game feel is judged by the developer in Play mode. Expose feel-related values (follow delay, scrape width, effect sizes, sounds) so they can be tuned without code changes.
- Ask before adding packages or third-party assets.
- The project uses git. Suggest a commit after each working step.
