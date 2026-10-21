# Repo Skills

This repository stores project-local Codex skills in `.codex/skills/`.

This project keeps its checked-in skill assets under `.codex/skills/` so skills, commands, and agent assets live under the same top-level Codex directory.

## Directory Contract

```text
.codex/
  skills/
    <skill-name>/
      SKILL.md
      scripts/
      references/
      assets/
      agents/
        openai.yaml
```

- `SKILL.md` is required and must include `name` and `description` front matter.
- `scripts/`, `references/`, and `assets/` are optional.
- `agents/openai.yaml` is optional metadata for appearance, dependencies, and invocation policy.
- Folders whose names start with `_` are scaffolding folders, not runnable skills.

## Working Conventions

- Keep each skill focused on one repeatable workflow.
- Prefer instructions over scripts unless deterministic behavior is necessary.
- Write descriptions with clear trigger boundaries so implicit invocation stays predictable.
- Put reusable reference material in `references/` instead of overloading `SKILL.md`.
- Keep skill names lowercase and hyphenated unless an established external name is clearer.

## Available Project Skills

**`.codex/skills/`**

- `new-agent`: Create project-scoped Codex agents and register them in this repository.
- `new-skill`: Create project-local Codex skills under `.codex/skills/`.
- `orchestrate`: Plan and execute multi-step work with scoped subagents, explicit workflows, and validation.

The checked-in `codex/` directory contains the `new-agent` and `new-skill` authoring skills. `orchestrate/` contains the orchestration skill. There is no project-local `analyze` skill or checked-in `_templates/skill-template/` directory.

Some agent definitions refer to skills supplied by the separately installed `swe-codex` plugin. That plugin is an external dependency and is not included under this repository's `plugins/` directory; install it through the user's Codex plugin setup before invoking those skills.


## Creating Skills

- Use the built-in `$skill-creator` when you want Codex to interview you and draft a skill.
- Use the project-local `new-skill` skill or `/new-skill <skill-name>` when you want this repository to scaffold a project-local skill folder and template files.
- For a manual scaffold, use the canonical front matter example below and follow the `new-skill` skill instructions; this repository does not currently include a local skill template directory.

## Example Front Matter

```yaml
---
name: example-skill
description: Explain exactly when this skill should and should not trigger.
---
```
