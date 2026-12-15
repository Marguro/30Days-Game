# Permanent Development Principles

Mandatory for **every** implementation in this project. Set by the project owner.

Goal: a modular, maintainable, content-scalable game that several developers can work on. Making a feature work is not enough; it must fit the whole project.

## 1. Existing project first
Before implementing: inspect the structure, previously implemented features, existing Managers, related scripts, components, data and events, and reuse what exists.
- No new Manager, Service, Controller or System without first checking for one that already fits.
- No new architecture just because it looks cleaner in isolation.
- Preserve working systems unless there is a clear technical reason.
- **Architectural changes must be explained and approved first.**

## 2. Managers
Each Manager coordinates one system and has:
one clear responsibility, a small predictable interface, few dependencies, no circular references, no duplicated responsibility, controlled communication, and is easy to inspect, debug and extend.
- No giant GameManager. No Managers for trivial functionality.

## 3. Modularity
Separate gameplay from UI, data from behavior, and configuration from hardcoded values. Prefer composition. Use interfaces or events where they give real decoupling. Changing one feature's internals must not force rewrites elsewhere.

## 4. Content-driven design
New customers, NPCs, items, products, deliveries, events, phases, interactions, rewards and difficulty values should be addable through ScriptableObjects, prefabs, serializable data or Inspector settings wherever that gives real benefit. Do not force data-driven design where a simple implementation is better.

## 5. Team collaboration
Clear folders and names, predictable responsibilities, explicit dependencies, well-defined public APIs, coordinated writes to shared state, no hidden Inspector dependencies, documented setup.

Every system documents:
1. Where it belongs
2. Which scripts are responsible
3. Which Managers it talks to
4. Which data it reads and modifies
5. Which events it listens to or publishes
6. Which systems depend on it

## 6. Code quality
Follow existing conventions. Readable methods, narrow access modifiers, few public fields, comments for complex logic, safe subscribe/unsubscribe, predictable initialization and cleanup.
Avoid: giant MonoBehaviours, excessive singletons, deep dependency chains, duplicate logic, needless abstraction, hardcoded configuration, uncontrolled global state. Optimize identified risks, not assumptions.

## 7. Pre-flight checklist (complete before any feature)
- [ ] Reviewed the existing architecture
- [ ] Identified related Managers and systems
- [ ] Checked for reusable functionality
- [ ] Identified dependencies and affected features
- [ ] Confirmed no duplicated logic
- [ ] Defined responsibilities and integration points
- [ ] Considered future content
- [ ] Considered multi-developer work
- [ ] Evaluated performance and memory
- [ ] Checked compatibility with existing features
- [ ] Prepared an implementation plan

State any item that cannot be verified. **Present the plan and wait for approval before modifying the project.**

## 8. After implementing
Verify integration, no regressions, no duplication, clear Manager responsibilities and documented dependencies; confirm new content needs no unnecessary rewrite; update the technical and architecture documentation to match the code.

## 9. Priority when choosing between approaches
1. Compatibility with existing architecture
2. Correct gameplay behavior
3. Clear separation of responsibilities
4. Maintainability
5. Team collaboration
6. Content extensibility
7. Performance and memory
8. Simplicity

No quick fixes that cost maintainability, no abstraction that costs performance, no rewriting working systems to adopt a pattern. Every architectural decision must solve a real requirement.
