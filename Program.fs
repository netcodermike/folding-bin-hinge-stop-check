open System
open System.Globalization
open System.IO

type Interval = { Lower: decimal; Upper: decimal }
type Panel = { Name: string; Change: Interval; Stop: Interval }

let culture = CultureInfo.InvariantCulture

let degrees (text: string) =
    let style = NumberStyles.AllowLeadingSign ||| NumberStyles.AllowDecimalPoint
    match Decimal.TryParse(text.Trim(), style, culture) with
    | true, value when abs value <= 3600m -> value
    | _ -> invalidArg "angle" "Angles must be decimal degrees between -3600 and 3600."

let limits low high =
    let result = { Lower = degrees low; Upper = degrees high }
    if result.Lower > result.Upper then
        invalidArg "angle" "Each lower limit must be at most its upper limit."
    result

let overlap first second =
    let low = max first.Lower second.Lower
    let high = min first.Upper second.Upper
    if low <= high then Some { Lower = low; Upper = high } else None

let load path =
    let rows = File.ReadAllLines(path)
    if rows.Length < 2 || rows[0] <> "panel\tchange_low\tchange_high\tstop_low\tstop_high" then
        invalidArg "path" "Use the panel and angle limit TSV header and at least one panel."
    let known = Collections.Generic.HashSet<string>(StringComparer.Ordinal)
    rows[1..]
    |> Array.mapi (fun index row ->
        let fields = row.Split('\t')
        if fields.Length <> 5 || String.IsNullOrWhiteSpace(fields[0]) || not (known.Add(fields[0].Trim())) then
            invalidArg "row" (sprintf "Row %d requires a unique panel name and four angle limits." (index + 2))
        { Name = fields[0].Trim(); Change = limits fields[1] fields[2]; Stop = limits fields[3] fields[4] })

let solve start target (panels: Panel array) =
    let forward = ResizeArray<Interval>()
    forward.Add({ Lower = start; Upper = start })
    let mutable firstBlocked = None
    for panel in panels do
        if firstBlocked.IsNone then
            let previous = forward[forward.Count - 1]
            let candidate = { Lower = previous.Lower + panel.Change.Lower
                              Upper = previous.Upper + panel.Change.Upper }
            match overlap candidate panel.Stop with
            | Some next -> forward.Add(next)
            | None -> firstBlocked <- Some panel.Name

    match firstBlocked with
    | Some name -> Error (sprintf "First unreachable panel: %s" name)
    | None ->
        let feasible = forward.ToArray()
        let last = feasible[panels.Length]
        let terminal =
            match target with
            | Some angle -> overlap last { Lower = angle; Upper = angle }
            | None -> Some last
        match terminal with
        | None -> Error (sprintf "Final target %s degrees is unreachable." ((Option.get target).ToString(culture)))
        | Some interval ->
            feasible[panels.Length] <- interval
            for index in [panels.Length - 1 .. -1 .. 0] do
                let change = panels[index].Change
                let next = feasible[index + 1]
                let admissibleBefore = { Lower = next.Lower - change.Upper
                                         Upper = next.Upper - change.Lower }
                feasible[index] <- overlap feasible[index] admissibleBefore |> Option.get
            Ok (forward.ToArray(), feasible)

let printInterval interval =
    sprintf "%s to %s" (interval.Lower.ToString("0.############################", culture))
                       (interval.Upper.ToString("0.############################", culture))

[<EntryPoint>]
let main args =
    try
        if args.Length < 2 || args.Length > 3 then
            invalidArg "args" "Usage: dotnet App.dll panels.tsv start-angle [target-angle]"
        let start = degrees args[1]
        let target = if args.Length = 3 then Some (degrees args[2]) else None
        let panels = load args[0]
        match solve start target panels with
        | Error reason -> printfn "No feasible chain. %s" reason
        | Ok (forward, feasible) ->
            printf "Feasible chain | Start angle: %s degrees" (start.ToString(culture))
            match target with
            | Some angle -> printfn " | Target angle: %s degrees" (angle.ToString(culture))
            | None -> printfn ""
            printfn "panel\treachable_prefix\tfeasible_whole_chain"
            panels |> Array.iteri (fun index panel ->
                printfn "%s\t%s\t%s" panel.Name (printInterval forward[index + 1]) (printInterval feasible[index + 1]))
        0
    with
    | :? IOException as error -> eprintfn "%s" error.Message; 2
    | :? UnauthorizedAccessException as error -> eprintfn "%s" error.Message; 2
    | :? ArgumentException as error -> eprintfn "%s" error.Message; 2
