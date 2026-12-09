# Rewrite inventory

What the old mod does and knows, written by F2 on 2026-12-10 from `legacy/`, the player documents, the git history and the decompiled game (`~/oni-rig/game-source`, build U60-766861). Nothing here was run in the game; questions only the game can answer are in `probes.md`.

- `parity-<thread>.md`: one per thread (F1, K1, K2, K3, S1 to S7, M1 to M4, E1, A1, X1). Every feature, key, setting, earcon and spoken behaviour of the old mod in that area, each line naming its old file. Lines starting "Changes:" or "Dropped:" are where the end state deliberately differs.
- `legacy-owners.md`: every file under `legacy/` with its owner thread, or "dropped" with the reason, and which parts of mixed files are kept.
- `side-screens.md`: all 89 side screen classes, grouped into the S1, S2 and S3 families, with the old reader, what it knew, the game's controls and a building that shows each.
- `tests.md`: every old test sorted into moves, rewritten as a specification, or goes, with its owner.
- `strings.md`: every class of `OniAccessStrings.cs` mapped to the area strings file it belongs in.
- `probes.md`: requests for the tester, by area.
- `plan-questions.md`: where the old code contradicts the plan's split of threads or the end state, by area, for the orchestrator.

The game quirks themselves are in `../rewrite-must-not-lose.md`, which F2 checked and extended at the same time.
