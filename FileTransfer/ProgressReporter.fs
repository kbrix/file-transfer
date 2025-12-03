module ProgressReporter

open System
open Options
open Dependencies

type ProgressState = {
    Current: int
    Total: int
    CurrentFile: string option
    StartTime: DateTime
    Quiet: bool
    Verbose: bool
}

type ProgressUpdate =
    | FileStarted of string
    | FileCompleted of string
    | FileSkipped of string
    | FileFailed of string * string
    | OverallProgress of int * int

let createProgressState total quiet verbose =
    {
        Current = 0
        Total = total
        CurrentFile = None
        StartTime = DateTime.Now
        Quiet = quiet
        Verbose = verbose
    }

let private clearCurrentLine () =
    if not Console.IsOutputRedirected then
        Console.Write("\r" + String(' ', Console.WindowWidth - 1) + "\r")

let private formatPercentage current total =
    if total = 0 then "0.00"
    else
        let percentage = (float current / float total) * 100.0
        $"%.2f{percentage}"

let private formatElapsedTime (elapsed: TimeSpan) =
    if elapsed.TotalHours >= 1.0 then
        $"{int elapsed.TotalHours:D2}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}"
    else
        $"{elapsed.Minutes:D2}:{elapsed.Seconds:D2}"

let private truncateFilename (filename: string) maxLength =
    if filename.Length <= maxLength then
        filename
    else
        // Keep first part and last part (including extension)
        let keepStart = (maxLength - 3) * 2 / 3
        let keepEnd = (maxLength - 3) - keepStart
        let startPart = filename.Substring(0, keepStart)
        let endPart = filename.Substring(filename.Length - keepEnd)
        $"{startPart}...{endPart}"

let private displayProgress (console: IConsole) state =
    if not state.Quiet then
        clearCurrentLine()
        let percentage = formatPercentage state.Current state.Total
        let elapsed = DateTime.Now - state.StartTime
        let elapsedStr = formatElapsedTime elapsed

        let progressText = $"{state.Current} out of {state.Total} ({percentage}%%) [{elapsedStr}]"

        match state.CurrentFile with
        | Some filename ->
            let displayName =
                if filename.Length > 40 then
                    "..." + filename.Substring(filename.Length - 37)
                else filename
            console.Write($"{progressText} - {displayName}")
        | None -> console.Write(progressText)

        Console.Out.Flush()

let updateProgress (console: IConsole) state update =
    let maxFilenameLength =
        if Console.IsOutputRedirected then 120
        else max 60 (Console.WindowWidth - 15) // Reserve space for status label

    let newState =
        match update with
        | FileStarted filename ->
            let updated = { state with CurrentFile = Some filename }
            if state.Verbose then
                clearCurrentLine()
                let displayName = truncateFilename filename maxFilenameLength
                console.WriteLine($"Starting:  {displayName}")
            updated

        | FileCompleted filename ->
            let updated = { state with Current = state.Current + 1; CurrentFile = None }
            if state.Verbose then
                clearCurrentLine()
                let displayName = truncateFilename filename maxFilenameLength
                console.WriteLine($"Completed: {displayName}")
            updated

        | FileSkipped filename ->
            let updated = { state with Current = state.Current + 1; CurrentFile = None }
            if state.Verbose then
                clearCurrentLine()
                let displayName = truncateFilename filename maxFilenameLength
                console.WriteLine($"Skipped:   {displayName}")
            updated

        | FileFailed (filename, error) ->
            let updated = { state with Current = state.Current + 1; CurrentFile = None }
            if not state.Quiet then
                clearCurrentLine()
                let displayName = truncateFilename filename maxFilenameLength
                console.WriteError($"Failed:    {displayName}")
                console.WriteError($"           Error: {error}")
            updated

        | OverallProgress (current, total) ->
            { state with Current = current; Total = total }

    displayProgress console newState
    newState

let finishProgress (console: IConsole) state =
    if not state.Quiet then
        clearCurrentLine()
        let elapsed = DateTime.Now - state.StartTime
        let elapsedStr = formatElapsedTime elapsed
        console.WriteLine($"Transfer completed: {state.Total} files in {elapsedStr}")