# CLAUDE.md

## Project Overview
This is a Unity 6 project for a small idle game prototype.

Unity version:
- `6000.2.10f1`

Primary code areas:
- Game code: `Assets/Scripts`
- Packages and local submodules: `Packages/manifest.json`

## Integrated AI Guidelines
General AI/code-generation preferences:
- Keep edits focused on the file or area relevant to the requested change.
- Do not remove existing code unless the requested change requires it.
- Do not delete existing files unless explicitly asked.
- Avoid garbage-producing code at all times, especially in gameplay and ECS paths.
- Prefer composition over inheritance. Use inheritance only when it matches existing project patterns or is clearly the least complex option.
- Always show code changes first and ask for permission to make the changes

DOTS-specific preferences:
- Do not use `IJobEntity`.
- Do not use idiomatic `foreach` in hot ECS paths.
- Prefer value types and avoid reference types in ECS code.
- Do not add properties to component structs when a variable could already be accessed

## General Instructions
- Keep changes focused and consistent with nearby code.
- Prefer existing project patterns over introducing new architecture.
- Do not remove existing code unless the requested change requires it.
- Do not delete files unless explicitly asked.
- Avoid broad refactors.
- Preserve Unity `.meta` files and serialized references.
- Do not generate `.meta` files. Let Unity create these.
- Do not edit generated files such as `.csproj` files, generated input action code, `Library`, `Temp`, `obj`, `Logs`, or `UserSettings`.
- When checking for null of Unity objects, use its lifetime instead. Use if (unityObject)... instead of if (unityObject != null).

## Unity Asset Safety
- Keep `.meta` files paired with their assets.
- Be careful editing `.unity`, `.prefab`, `.asset`, `.asmdef`, and Addressables files.
- Preserve Unity YAML IDs, GUIDs, and object references.
- Avoid manual asset YAML edits unless they are clearly required and minimal.
- Do not modify `ProjectSettings` or `Packages` unless the task explicitly requires it.

## Assembly Structure
- Use existing `Game.*` asmdefs and place new files in the matching feature folder.
- Keep dependencies flowing through existing assemblies rather than adding broad references.
- Do not add asmdef references casually; check nearby asmdefs first.

## DOTS / ECS Style
- Prefer existing project ECS patterns:
  - `ISystem` with explicit `EntityQuery`, type handles, and `IJobChunk`
  - `SystemBase` or custom `JobSystemBase` where nearby systems use it
  - explicit `EntityTypeHandle`, `ComponentTypeHandle<T>`, `BufferTypeHandle<T>`, and `ComponentLookup<T>`
  - `ChunkEntityEnumerator` when enabled masks are involved
- Do not introduce `IJobEntity` unless explicitly requested.
- Avoid idiomatic `foreach` in ECS systems and jobs.
- Prefer `IJobChunk` for chunk iteration.
- Use `EntityQueryBuilder` and `RequireForUpdate` where appropriate.
- Update type handles/lookups before scheduling jobs.
- Add `[BurstCompile]` to jobs and compatible systems.
- Keep ECS component data unmanaged/blittable when possible.
- Avoid managed allocations, LINQ, boxing, closures, reflection, and string work in hot paths.
- Use `Unity.Mathematics`, `Unity.Collections`, and native containers for Burst/job code.
- Dispose native containers deterministically, or use `state.WorldUpdateAllocator` when lifetime is frame-scoped.
- In job structs, write the ECS handle variables first like ComponentLookup and ComponentTypeHandle before other variable types.

## Structural Changes And Events
- Use `EntityCommandBuffer` for structural changes in jobs and systems unless immediate changes are intentionally required.
- Prefer `EndSimulationEntityCommandBufferSystem` when matching nearby systems.
- Call `AddJobHandleForProducer` after scheduling jobs that write to ECBs.
- Use `GameEventSystem` for project event flows where existing code does so.
- When producing BovineLabs events from jobs, create the writer from `GameEventSystem` and register producer dependencies.

## Simulation Groups And Ordering
- Many gameplay systems run in `ScalableTimeSystemGroup`; use it for time-scaled simulation when consistent with nearby systems.
- Use `UpdateBefore` and `UpdateAfter` only when ordering is required.
- Keep GOAP, task, condition resolver, consideration, and atom action systems in the same style as their neighboring feature systems.
- Be careful changing ordering around task assignment, GOAP planning/execution, persistence, and view preparation.

## Authoring And Baking
- Use authoring MonoBehaviours only for editor/inspector-facing data or scene/prefab hooks.
- Keep authoring classes separate from runtime component data.
- Avoid managed references in runtime ECS components unless the surrounding feature already uses them intentionally.

## Performance
- Treat per-frame ECS code as allocation-sensitive.
- Avoid garbage-producing APIs in gameplay systems.
- Avoid LINQ and managed collection allocations in systems/jobs.
- Prefer value types, explicit loops, native collections, and cached handles/lookups.
- Do not add premature abstractions that obscure data flow in hot code.

## C# Style
- Follow nearby formatting and naming.
- Most game code uses namespace `Game`.
- Use clear domain names for components, systems, jobs, events, authoring classes, and bakers.
- Keep comments short and useful, especially around non-obvious scheduling, ordering, persistence, or Burst constraints.
- Prefer explicit data flow over hidden state.

## Tests And Validation
- Prefer Unity Edit Mode tests for focused logic changes.
- If command-line Unity is available, run relevant Edit Mode tests through the Unity Test Runner.
- If tests cannot be run, at least reason through compile risks and mention what was not validated.
- For DOTS changes, verify:
  - correct system group/order,
  - correct query filters,
  - type handles/lookups are updated,
  - dependencies are assigned,
  - ECB/event producer handles are registered,
  - native containers are disposed or scoped correctly,
  - Burst compatibility is preserved.

## Dependency Rules
- Do not add packages unless explicitly requested or clearly necessary.
- Prefer existing Unity packages and local `Common*`, `CommonEcs*`, `Game.*`, and BovineLabs utilities.
- Be cautious with `Packages/manifest.json` because many dependencies point to local submodules.

## Before Finishing
- Summarize what changed and why.
- Mention validation performed.
- Mention validation that could not be run.
- Call out risks involving Unity serialization, asmdef dependencies, DOTS system ordering, persistence, or save/load compatibility.

