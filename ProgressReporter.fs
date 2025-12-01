module ProgressReporter

open System
open Options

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

let private displayProgress state =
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
            printf $"{progressText} - {displayName}"
        | None -> printf $"{progressText}"
        
        Console.Out.Flush()

let updateProgress state update =
    let newState =
        match update with
        | FileStarted filename ->
            let updated = { state with CurrentFile = Some filename }
            if state.Verbose then
                clearCurrentLine()
                printfn $"Starting: {filename}"
            updated

        | FileCompleted filename ->
            let updated = { state with Current = state.Current + 1; CurrentFile = None }
            if state.Verbose then
                clearCurrentLine()
                printfn $"Completed: {filename}"
            updated

        | FileSkipped filename ->
            let updated = { state with Current = state.Current + 1; CurrentFile = None }
            if state.Verbose then
                clearCurrentLine()
                printfn $"Skipped: {filename}"
            updated

        | FileFailed (filename, error) ->
            let updated = { state with Current = state.Current + 1; CurrentFile = None }
            if not state.Quiet then
                clearCurrentLine()
                eprintfn $"Failed: {filename} - {error}"
            updated

        | OverallProgress (current, total) ->
            { state with Current = current; Total = total }

    displayProgress newState
    newState

let finishProgress state =
    if not state.Quiet then
        clearCurrentLine()
        let elapsed = DateTime.Now - state.StartTime
        let elapsedStr = formatElapsedTime elapsed
        printfn $"Transfer completed: {state.Total} files in {elapsedStr}"