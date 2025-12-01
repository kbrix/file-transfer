open System
open CommandLine
open Options
open FileTransfer
open Dependencies

let private validateArguments (options: Options) =
    let errors = ResizeArray<string>()
    
    if not (System.IO.File.Exists(options.Source) || System.IO.Directory.Exists(options.Source)) then
        errors.Add $"Source path does not exist: %s{options.Source}"

    if System.IO.File.Exists(options.Source) && options.Recursive then
        errors.Add("Cannot use --recursive flag when source is a file")
    
    if options.RetryDelay < 0 then
        errors.Add("Retry delay cannot be negative")
    
    if options.Quiet && options.Verbose then
        errors.Add("Cannot use both --quiet and --verbose flags")
    
    if errors.Count > 0 then
        Result.Error (String.Join(Environment.NewLine, errors))
    else
        Result.Ok options

let private runTransfer (options: Options) =
    match validateArguments options with
    | Ok validOptions ->
        try
            let deps = createProductionDependencies()
            let summary = Reader.run (transferFiles validOptions) deps
            if summary.FailedTransfers > 0 then 1 else 0
        with
        | ex ->
            eprintfn $"Fatal error: {ex.Message}"
            if validOptions.Verbose then
                eprintfn $"Stack trace: {ex.StackTrace}"
            2
    | Error errorMessage ->
        eprintfn $"Error: {errorMessage}"
        1

let private handleParseError (errors: seq<Error>) =
    for error in errors do
        match error.Tag with
        | ErrorType.HelpRequestedError -> () // Help is already displayed
        | ErrorType.VersionRequestedError -> () // Version is already displayed
        | _ -> eprintfn $"Error: {error}"
    1

[<EntryPoint>]
let main argv =
    try
        let parserResult = Parser.Default.ParseArguments<Options>(argv)
        
        match parserResult with
        | :? Parsed<Options> as parsed ->
            runTransfer parsed.Value
        | :? NotParsed<Options> as notParsed ->
            handleParseError notParsed.Errors
        | _ ->
            eprintfn "Unexpected parse result"
            1
    with
    | ex ->
        eprintfn $"Unhandled exception: {ex.Message}"
        2