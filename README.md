# My FCPL lab capstone

*The FCPL lab runs as **SharpQuest**, the quest to learn C#. That's why the tooling and some code say SharpQuest.*

Recipe Book & Meal Planner

Recipes, a week of meals, and the shopping list that writes itself.

You build a recipe book that plans: recipes with their ingredients, a week of meals chosen from them, and a shopping list added up for you. Then the questions: "what can I cook with what's in the fridge?", "how much pasta do I need for this week?", "which recipes are under 30 minutes and vegetarian?"

    Your items: recipes — name, category, cuisine, time, servings, ingredients with quantities
    Where the data comes from: TheMealDB (free, with a public test key) — or your own family recipes
    Something happens when: a recipe is added, or the plan changes the shopping list
    Parent and children: a Category has many recipes
    What you'll look at: the recipe book, searchable, and the week's plan

### Session 7 — LINQ
- **Classes added/changed:** `RecipeQueries` (extension methods), `Lab07Wiring`.
- **What they do:** Answer queries: A-Z sorting, pagination for recipe browsing, longest names, dashboard summary statistics, vegetarian under 30 minutes, and fridge matching.
- **Where you'll see it working:** In `Program.cs` console demo, in `RecipeTests.cs`, and in the UI recipe list pagination.

### Session 8 — Persistence & async
- **Classes added/changed:** `RecipeFile` (storage), `RecipeDto` / `RecipeMapper`, `CookingHistoryEntry`, `RecipeStore`, `Lab08Wiring`.
- **What they do:** Asynchronous save and load to/from JSON for recipes (preserving every subtype `BakedRecipe`, `StovetopRecipe`, `NoCookRecipe` and ingredient lines), fridge contents, meal plans, and cooking history across restarts.
- **Where you'll see it working:** In `Program.cs` save/load demo round-trip, in `RecipeTests.cs`, and in contract tests.

### Session 9 — UI (A window)
- **Classes added/changed:** `RelayCommand`, `CatalogueViewModel`, `Lab09Wiring`, `App.axaml`, `MainWindow.axaml`.
- **What they do:** Provide an MVVM desktop window with dynamic search filtering, observable recipe listing, selection details, and item removal via command binding.
- **Where you'll see it working:** By running `dotnet run --project src/Capstone.Ui` to open the graphical window, and in the 43 automated contract tests.

### Session 10 — Web API
- **Classes added/changed:** `CatalogueApi`, `ApiKey`, `Lab10Wiring`, `Program.cs` (in `src/Capstone.Api/`), and `RecipeMapper` (`JsonOptions`).
- **What they do:** Expose the recipe store over HTTP with four REST endpoints (`GET /items`, `GET /items/{id}`, `POST /items`, `DELETE /items/{id}`), register `IItemStore` via dependency injection, and guard write endpoints with `X-Api-Key` checked against configuration.
- **Where you'll see it working:** By running `dotnet run --project src/Capstone.Api --launch-profile http` (browsing `GET /items`, testing `POST`/`DELETE` in `Capstone.Api.http`), and in the 40 Lab 10 contract tests.

### Optional API + database integration
- **Classes added/changed:** `RecipeImporter` and `Program.cs` in `src/Capstone.Api/`.
- **What they do:** Explicitly import recipes from JSON into the configured SQLite database; existing IDs are skipped, not overwritten, and regular API startup never imports JSON.
- **Where you'll see it working:** From the repository root, run `dotnet run --project src/Capstone.Api -- --import-recipes` to import `src/Capstone.Ui/recipes.json`, then start the API normally and browse `GET /items`.

### Session 11 — Database
- **Classes added/changed:** `RecipeDatabase`, `RecipeRow`, `CategoryRow`, `CapstoneDb`, and `Lab11Wiring`.
- **What they do:** Persist recipes and their kinds in SQLite, with a one-to-many category relationship; deleting a category leaves its recipes ungrouped.
- **Where you'll see it working:** In the Lab 11 SQLite contract tests, which reopen the database file and inspect its migration history and foreign key.

### Session 12 — Reflection
- **Classes added/changed:** `Recipe`, `ShowAttribute`, `RecipeDetails`, `CheckAttribute`, `CheckRunner`, `RecipeChecks`, and `Lab12Wiring`.
- **What they do:** Label recipe properties for reflection-based details and discover and run checks of the recipe model.
- **Where you'll see it working:** Run `dotnet run --project src/Capstone.App -- --check` or `dotnet run --project src/Capstone.App -- --show`.

### Run the API with SQLite
- `src/Capstone.Api/appsettings.json` configures `Capstone:Database` as `data/recipes.db`; relative paths are resolved from the API content root and migrations are applied when the API first uses the store.
- Set `Capstone__ApiKey` in the environment before running the API; POST and DELETE require this key in the `X-Api-Key` header. On macOS/Linux: `Capstone__ApiKey=dev-key dotnet run --project src/Capstone.Api --launch-profile http`.
- The API keeps the same endpoints. With SQLite configured, recipes added through POST remain available after restart; without a database setting, it falls back to the in-memory store and its existing JSON seed.
- To import the desktop UI's existing recipes once, run `dotnet run --project src/Capstone.Api -- --import-recipes` from the repository root; pass a JSON path after the flag to import another file (relative paths are from the repository root). The command needs `Capstone:Database` configured, prints imported/skipped counts, and exits without starting the API.
- Imports skip IDs already in SQLite and never overwrite them. Re-running is safe for existing rows, but an explicitly rerun import can add a JSON recipe again if you previously deleted it from SQLite. The desktop UI continues using its JSON file; it does not sync changes with the API database.


---

## Getting your own copy (session 1, browser only)

1. On the course template page (<https://github.com/x86bogdan/sharpquest-2026>), click **Use this template → Create a new repository**. Not *Fork*: a fork of a public repository is public.
2. Owner: you. Name: anything, e.g. `fcpl-lab`. Visibility: **Private**.
3. In your new repository: **Settings → Collaborators → Add people** → `x86bogdan`.
4. Open `README.md`, click the pencil, fill in the section above, **Commit changes**.
5. Paste your repository's URL into the claim form, along with your avatar.

That's all for session 1. Cloning and pushing start in session 2.

## Every lab, the same loop

```
sq update      # at the start of the lab: fetch new contracts, reference solutions and catch-up kits
sq test        # as often as you like: build + run everything, see what's left
git push       # when it's green: CI runs the same tests and records your result
```

On Windows, run `sq` from the repository folder (in PowerShell: `.\sq test`). On Linux or macOS: `./sq.sh test`.
`sq` is a small C# program (`sq.cs`), run by `dotnet run --file sq.cs`. You can read it — session 12 explains how it works.

**Labs you haven't started show as "not started", not as failures.** Contracts can appear before their session. A lab starts when you add its wiring class (see `src/Capstone.Core/Wiring/`).

**Missed a lab, or didn't finish it?** After each session, `sq update` brings one of two things for that lab:

- **A catch-up kit, in `catchup/LabNN/`**, for the labs that later labs build on (02, 05, 06 and 08). It's the smallest working piece that lets you carry on, written for no particular theme. Copy its files into `src/Capstone.Core/CatchUp/` and next week's lab works. **It earns nothing for the lab you missed:** the tests ignore it, so that lab stays *not started*, and a wiring class of your own that hands back the kit's objects fails by name. To get the points, write your own version for your own theme, stop using the kit, and recover the lab in session 13 or 14. `catchup/README.md` has the details.
- **A reference solution, in `reference/LabNN/`**, for every other lab: one theme's solution. If it's your theme you may copy it (say so in this README). Otherwise read it for the shape and write your own.

Late work and recovery (each worth up to 8; at most 2 recoveries per recovery session, 4 in total) are explained in the [course contract](https://github.com/x86bogdan/fcpl-2026/blob/main/CONTRACT.md).

## What's in here

| Path | What it is | Yours? |
|---|---|---|
| `src/Capstone.Core/` | Your domain: types, logic, storage. The tests look here. | ✅ |
| `src/Capstone.Core/Wiring/` | One small class per lab that tells the tests how to create your objects | ✅ |
| `src/Capstone.App/` | The program you run. Keep it thin. | ✅ |
| `tests/Capstone.Tests/` | Your own tests (from session 3) | ✅ |
| `Directory.Packages.local.props` | Extra NuGet packages you want (create it if you need it) | ✅ |
| `contracts/` | Each lab's interfaces and the tests that grade them | 🔒 read, don't edit |
| `reference/` | One theme's solution for each finished lab that isn't a kit lab | 🔒 read, don't edit |
| `catchup/` | Catch-up kits for Labs 02, 05, 06 and 08, once published | 🔒 copy from, don't edit |
| `Directory.Build.*`, `Directory.Packages.props`, `global.json` | Shared build settings | 🔒 |
| `sq.cs`, `sq.cmd`, `sq.sh`, `.github/workflows/ci.yml` | Tooling | 🔒 |

🔒 files are replaced with the official copies by `sq update`, and again by CI before it grades. Editing them changes nothing that counts. It only makes your local results disagree with the recorded ones.

## How this is graded

Each lab is worth 10 points: **Contract 40%**, **Change 30%**, **Comprehension 30%**.

- **Contract** comes from the contract tests. The number that counts is the one CI records when you push, not the one on your screen.
- **Change** and **Comprehension** happen in the room: a small live modification to your code, and two "why" questions about it. AI and tutorials are allowed if you say so. What's graded is whether you can work with the code you submitted.

The full rules are in the [course contract](https://github.com/x86bogdan/fcpl-2026/blob/main/CONTRACT.md).

## Rules the build enforces

- **Zero nullable warnings.** In this repository, a nullable warning is a build error. `#nullable disable` compiles, but it gets flagged to your instructor.
- **.NET 10.** `global.json` pins the SDK so every machine in the room builds the same way.
