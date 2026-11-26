# Valheim Danish

Fills in and corrects Valheim's Danish translation. Installed on the client; it changes nothing
unless the game's language is set to Dansk.

## What vanilla already has

Valheim ships a Danish translation. It is a community translation, which the language list marks
`Dansk*`, and it is chosen in Settings, or automatically on a first start whose platform locale is
`da-DK`. Measured in Valheim 1.0.20 by loading the game's 13 localization tables in the game's own
order and with its own fallback rule:

| | Strings | English words |
| --- | --- | --- |
| Every string the game loads | 6050 | |
| Shown in English when Danish is selected | 1779 | about 10,000 |
| Of those, the ones a PC player can see | 1459 | 8746 |

A string without a Danish cell falls back to the English one, so Danish players see a mix. The gap
is mostly items (277), building pieces (266), the titles given to fallen vikings (202, the whole
`localization_warriortitles` table), sound captions (132), achievements (106) and fallen viking
lines (80). The rest are PlayStation, Xbox and Switch strings, dead `OLD` and `UNUSED` keys, and the
language names, which are written in their own language on purpose.

The Danish that is there is sound: 2 of its 4457 strings in the main table lose a `<color>` tag
(`tutorial_wishbone_text`, `tutorial_smelter_text`), and no `$` or `{}` placeholder is dropped.

## Without a mod

- **Use the built-in Danish.** Settings, Dansk. No install, works on any server, and about 80% of
  the text is Danish.
- **Report translation mistakes to Iron Gate.** The Valheim website has a form for translation
  problems. That fixes it for everyone, but Iron Gate decides what goes in and when, and no public
  process for contributing the missing strings could be found.
- **Edit the game's assets.** The tables are TextAssets inside `valheim_Data/resources.assets`
  (80 MB). Writing new Danish cells into them works and needs no BepInEx, but every Valheim update
  replaces that file, Steam's file check reverts it, and handing it out means handing out a
  modified copy of Iron Gate's game file. Valheim reads translations from nowhere else: `Localization` loads only the tables
  listed in its `LocalizationSettings` asset.

So the gaps can only be filled reliably by a mod. The GoatTech mods' own messages, such as the
raid wave counts from Creatures, are plain English in their code and cannot be translated by any of
the above.

## How it works

`Danish.csv` is embedded in the DLL. After the game loads a language (`Localization.SetupLanguage`),
the mod, if that language is Danish, puts every row with a Danish cell on top of what the game
loaded. A row can fill a gap or replace an existing community translation. Switching to another
language reloads that language from scratch, so nothing of the mod remains.

Every time Danish loads, the log says how many of the mod's translations were applied and how many
strings still show in English. With the worklist still untranslated:

```
Danish: 0 translation(s) from this mod applied, 1459 string(s) still show in English, checked in 80 ms.
```

It warns, naming the keys, when a translation was made for English text that the game has since
changed, when a key is gone from the game, and when a key is listed twice.

## Translating

`Danish.csv` has the columns `key`, `English` and `Danish`, quoted the way the game's own tables
are, and is read with the game's own parser. It starts as a worklist of the 1459 strings a PC
player sees in English, with the Danish cell empty. A row with an empty Danish cell changes nothing.

- `English` is the game's text the translation was made from. It is never shown, but it is how the
  mod notices a stale translation after an update, so leave it as the game has it.
- Keep `$tokens`, `$1` and `{name}` placeholders, `<color=...>...</color>` tags and line breaks.
  The game fills these in, and a missing one shows as a gap or as raw text.
- To correct an existing community translation, add a row for its key.
- The `_m` and `_f` titles in `fallenwarrior_*` are for male and female characters.

## After a Valheim update

Build with `-p:DebugTools=true`, start the game in Danish, and the mod writes
`BepInEx/config/valheim.danish.worklist.csv`: the game's current gaps in the game's order, with
every translation already made carried over. Copy it over `Danish.csv`; `git diff` then shows the
new strings, the English that changed under a translation, and the rows Iron Gate has since
translated themselves, which drop out.

## Server Authority

With mod validation on, Server Authority refuses a client plugin that the server does not run,
unless its GUID `valheim.danish` is in `ModValidation.AllowedClientMods`. The mod is not yet part
of the GoatTech release; adding it means either shipping it in the set on the server and every
client, or listing it in the release server config so that only players who want Danish install
it.

## Building

```bash
dotnet build src/ValheimDanish -c Release
```

The game's assemblies are found in the usual Steam locations, or set `VALHEIM_MANAGED` to the
`Managed` folder. Set `VALHEIM_PLUGINS` to a BepInEx plugins folder to have each build copied there.

After every Valheim update, check that every `[HarmonyPatch]` target still resolves:

```bash
dotnet run --project tools/PatchCheck -c Release -- \
  src/ValheimDanish/bin/Release/ValheimDanish.dll \
  ~/.local/share/Steam/steamapps/common/Valheim/valheim_Data/Managed
```

## Layout

```
Danish.csv               The translations, embedded in the DLL
src/ValheimDanish/
  Plugin.cs              Entry point
  Translations.cs        Reads Danish.csv and applies it when Danish loads
  Coverage.cs            Logs what is applied and what is stale; writes the worklist in debug builds
  Patches/               Harmony hooks
tools/PatchCheck/        Resolves every patch target against the game assemblies
```
