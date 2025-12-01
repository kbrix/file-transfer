module RetryLogic

open System
open Dependencies

type RetryResult<'T> =
    | Success of 'T
    | Failed of string

type RetryConfig = {
    MaxAttempts: int
    DelayMs: int
    Verbose: bool
}

let createRetryConfig delayMs verbose =
    {
        MaxAttempts = 2  // Original attempt + 1 retry = 2 total attempts
        DelayMs = delayMs
        Verbose = verbose
    }

let executeWithRetry config operationName operation = Reader (fun (deps: AppDependencies) ->
    let logRetryAttempt attemptNumber =
        if config.Verbose then
            deps.Console.WriteError($"Retry attempt {attemptNumber} for operation: {operationName}")

    let delay () =
        if config.DelayMs > 0 then
            deps.Time.Sleep(config.DelayMs)

    let rec attempt attemptNumber =
        try
            let result = operation()
            Success result
        with
        | ex ->
            if attemptNumber < config.MaxAttempts then
                if config.Verbose then
                    logRetryAttempt attemptNumber
                delay()
                attempt (attemptNumber + 1)
            else
                Failed ex.Message

    attempt 1)