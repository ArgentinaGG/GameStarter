# Copilot Instructions

Starting template.

## General Guidelines
- Project does not need legacy support for anything. The game is not out yet and can be updated freely.
- Localization: English is the default language, and `en.json` is the source of truth. During development, use localization keys for all player-facing text instead of hardcoding strings. Add or update the English text in `en.json` only. Do not create or update translations until I confirm the game is ready for release. At that point, translate the values in `en.json` into the languages listed in `Modules\Localization\LocalizationConfig`, keeping the keys unchanged.

## Coding Guidance

## Agents
- Do not try to build the solution. Do not ask. I don't want that.
- Do not create a Plan at the end of your response. I will create the plan myself.