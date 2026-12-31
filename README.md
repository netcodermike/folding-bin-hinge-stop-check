# Folding Bin Hinge Stop Check

Compose synthetic hinge angle ranges and compare allowed orientations across linked panels.

![Output from the bundled sample run](docs/demo.webp)

## Interactive explorer

[Open the browser version](https://surfingcoder.com/apps/folding-bin-hinge-stop-check/) or open `index.html` directly from a local checkout. The page runs offline without a server. Change panel limits and compare what each hinge can reach alone with what still allows the lid to fit.

Save the input as TSV and pass the starting angle 0. Open **Inspect results** for the numerical breakdown. The browser controls cover a bounded example. The command-line interface below supports the full input format.

![Feasible hinge angles](docs/explorer.webp)

## Run

Use .NET 8 SDK. The F# library is available from the SDK’s bundled packages.

```sh
dotnet build --configuration Release --nologo
dotnet bin/Release/net8.0/App.dll sample.tsv 0
```

List panels in linked order. Change limits are relative to the preceding panel. Stop limits are absolute. The second command argument is the starting orientation. Angles are unwrapped decimal degrees. The first interval on each row accounts for the panels through that row. The second accounts for the entire sequence, including later stops. The bundled blocked example shows how an infeasible chain is reported.

Pass an optional third argument to check a target angle for the final panel. For example, `dotnet bin/Release/net8.0/App.dll sample.tsv 0 42` shows which angles at each earlier panel can reach 42° at the lid.

Run `python check.py` with Python 3.11 or newer to verify the sample, input errors, and reachable and unreachable targets.

After building the CLI as described above, run `node --test explorer.test.cjs` with Node.js 22 or newer to check the interactive model, edge case and exported inputs against the original program.
