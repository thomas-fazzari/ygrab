# Dear Clanker

This repository contains **YGrab**, a .NET 11 app that downloads albums and tracks from YouTube Music, with a Python part for the catalog. Read `docs/ARCHITECTURE.md`.

## Code guidelines

- Prefer early returns and small helpers to compound conditions and nested ternaries.
- No comments or docstrings by default. Add one only for what the code or the signature cannot show. A `//` or `#` comment stays within 2 lines.
- A docstring has a one-sentence `<summary>`. Put details in `<remarks>`, with one `<para>` per idea and a `<list>` for an enumeration.
- Use `string.IsNullOrWhiteSpace`, not `string.IsNullOrEmpty`.
- A collection parameter that the method does not change takes `IReadOnlyList`, `IReadOnlyCollection` or `IEnumerable`.
- Change only what the task needs. Write no interim code. Report unrelated problems instead of fixing them.
- Ask before you:
  - relax an architecture test, an analyzer severity or a banned symbol
  - add a lock or hold one across I/O or another wait
  - change the SQLite schema (migration), the HTTP API or the signature of an exported Python function
  - change a rate-limit setting (pause between tracks, cooldown, backoff, yt-dlp retry and sleep arguments)
  - add or bump a Python dependency
  - stage, commit, switch branches or change the git state in any other way

### Python

- The exported functions of `yt_music.py` return tuples, lists and dicts of primitives. Name fields with `Annotated[..., "@Name"]`. CSnakes has no dataclass support.
- Regenerate `requirements.txt` with `uv export` after you change `uv.lock`.

### Tests

- Write few tests. Add one only when its failure reveals broken behavior that the code does not show at a glance. Never test obvious code or wiring.
- Never copy a production constant or value into a test. Make it `internal` and use it.
- Drive time with `FakeTimeProvider`. Wait for an effect the test can observe.

## Prose

In comments, docs and pull requests:

- Use short sentences and common words. No semicolons or em dashes.
- Cut a sentence that says nothing instead of rewording it.
- State the specific number, case, command or behavior, never a vague claim.
- No filler ("note that", "in summary"), inflated words ("robust", "seamless", "leverage") or empty adverbs ("simply", "just").
- State the fact, not "not X, but Y".
- Use the present tense and one term per concept.
- Never narrate history or refer to the task or the conversation.
- No emoji or decorative characters.
