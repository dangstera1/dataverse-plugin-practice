# Dataverse plugin practice

Practice project for Dynamics 365 / Dataverse development: two server-side plugins, a model-driven
form script, a Dataverse solution that packages them, and a CI pipeline. Built to learn the platform
hands-on, with tests that run without a Dynamics environment.

## What's here
| Part | What it does | Tested with |
|---|---|---|
| `CreateTaskOnApproval` (C#, net48) | When a Field Request's status changes to Approved, creates a follow-up Task (Update, PostOperation, PreImage) | FakeXrmEasy |
| `BlockDeleteWithBcOrder` (C#) | Blocks deleting an opportunity linked to a Business Central order (Delete, PreValidation) | FakeXrmEasy |
| `formscripts/` (TypeScript) | On the Field Request form: shows and requires "Approved by" and shows a notice when Approved | Vitest + xrm-mock |
| `solution/` | Dataverse solution packaging the plugin assembly and the form script web resource; Release builds a managed solution | `dotnet build` |
| `.github/workflows/ci.yml` | Typecheck → test → bundle → package → upload the managed solution | GitHub Actions |

The form script helps the user; the plugin enforces the rule on every save (API, import, flows).
Tests were mutation-checked: each line of logic was broken on purpose to confirm a test fails.

## Run it
    dotnet test dataverse-plugin-practice.slnx
    cd formscripts; npm ci; npm test

Building the plugin needs a strong-name key (`dataverse-plugin-practice.snk`, not committed).

## Limits
No Dynamics environment was used. The tables (`new_fieldrequest`, etc.) are invented, and plugin
steps aren't in the solution; in a real project they're registered in a dev environment and synced
with `pac solution sync`. The solution zip builds, but won't import as-is.
