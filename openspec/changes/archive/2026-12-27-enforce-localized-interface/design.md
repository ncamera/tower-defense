# Design

## Context

The PC client draws text on custom Godot canvases. English source phrases currently serve as dictionary keys, while some dynamic text comes from the simulation. Existing device settings persist a language toggle.

## Goals / Non-Goals

Keep every shipped label reviewable in both languages. Separate values and saved data from their rendering. Keep engine-free simulation code intact. This iteration targets the two existing left-to-right languages and bounded integer counts.

## Decisions

- Use domain-prefixed stable keys with paired embedded JSON. Editing a phrase no longer changes its identity. Automatic scene extraction alone misses the custom C# drawing paths.
- Use explicit cultures for formatting and complete messages for sentences. Resolve physical key labels from the platform and retain physical input semantics.
- Keep the expressive blackletter headings. Use a bundled variable signage face with tabular numerals for dense text instead of synthetic emboldening.
- Check source and catalog integrity before release. Exercise live screens separately because static checks cannot establish spatial layout or translation quality.

## Risks / Trade-offs

- New drawing paths can evade pattern checks. Scan new source files and review any exemptions.
- Font metrics can shrink labels. Compare real screenshots at 720p, including large text and dense panels.
- Future locales may require more plural categories, shaping, mirroring and alternate assets. Require a dedicated review before enabling them.

## Migration Plan

Ship catalogs, fonts and code together. Leave the existing preference and UTC profile fields unchanged. Reverting the client and its packaged resources together preserves save compatibility.
