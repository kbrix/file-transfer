module FileTransfer

open System
open System.IO
open Options
open Dependencies
open Checksum
open RetryLogic
open UserInteraction
open ProgressReporter

module Result =
    let bind f result =
        match result with
        | Ok value -> f value
        | Error error -> Error error

    let map f result =
        match result with
        | Ok value -> Ok (f value)
        | Error error -> Error error

    let get result =
        match result with
        | Ok value -> value
        | Error error -> failwith error

type TransferResult = {
    SourceFile: string
    DestinationFile: string
    Success: bool
    Error: string option
    ChecksumVerified: bool
    Skipped: bool
}

type TransferSummary = {
    TotalFiles: int
    SuccessfulTransfers: int
    FailedTransfers: int
    SkippedFiles: int
    ChecksumFailures: int
}

let private ensureDirectoryExists dirPath = Reader (fun (deps: AppDependencies) ->
    if not (deps.FileSystem.DirectoryExists(dirPath)) then
        deps.FileSystem.CreateDirectory(dirPath))

let private getRelativePath basePath fullPath = Reader (fun (deps: AppDependencies) ->
    let baseUri = Uri(basePath + Path.DirectorySeparatorChar.ToString())
    let fullUri = Uri(fullPath)
    baseUri.MakeRelativeUri(fullUri).ToString().Replace('/', Path.DirectorySeparatorChar))

let private copyFileWithVerification options retryConfig sourceFile destinationFile = Reader (fun deps ->
    let performCopyWithRetry () =
        Reader.run (executeWithRetry retryConfig "file copy" (fun () ->
            if not options.DryRun then
                deps.FileSystem.CopyFile((sourceFile, destinationFile, true))
        )) deps

    let performChecksumWithRetry () =
        if options.DryRun then
            Success ()
        else
            Reader.run (executeWithRetry retryConfig "checksum verification" (fun () ->
                match Reader.run (computeFileChecksum options.ChecksumAlgorithm sourceFile) deps,
                      Reader.run (computeFileChecksum options.ChecksumAlgorithm destinationFile) deps with
                | Some sourceChecksum, Some destChecksum when compareChecksums sourceChecksum destChecksum ->
                    ()
                | Some _, Some _ ->
                    failwith "Checksum verification failed"
                | None, _ ->
                    failwith "Could not compute source file checksum"
                | _, None ->
                    failwith "Could not compute destination file checksum"
            )) deps

    let createResult success error checksum =
        { SourceFile = sourceFile; DestinationFile = destinationFile; Success = success; 
          Error = error; ChecksumVerified = checksum; Skipped = false }

    // Railway-oriented programming pipeline
    match performCopyWithRetry() with
    | Success _ ->
        match performChecksumWithRetry() with
        | Success _ -> createResult true None true
        | Failed error -> createResult false (Some error) false
    | Failed error ->
        createResult false (Some error) false)

let private transferSingleFile options retryConfig sourceFile destinationDir rememberedChoice = Reader (fun deps ->
    let fileName = deps.FileSystem.GetFileName(sourceFile)
    let destinationFile = deps.FileSystem.Combine((destinationDir, fileName))
    
    let prepareDestination () =
        Reader.run (ensureDirectoryExists destinationDir) deps
        Ok destinationFile
    
    let checkConflict destinationFile =
        if deps.FileSystem.FileExists(destinationFile) then
            let resolution = Reader.run (resolveConflict options.OverwriteMode sourceFile destinationFile rememberedChoice) deps
            let newChoice = 
                match resolution with
                | ConflictResolution.Skip -> 
                    if shouldRememberChoice options.OverwriteMode resolution then Some resolution else rememberedChoice
                | ConflictResolution.SkipAll -> Some resolution
                | ConflictResolution.Overwrite -> rememberedChoice
                | ConflictResolution.OverwriteAll -> Some resolution
            
            match resolution with
            | ConflictResolution.Skip | ConflictResolution.SkipAll -> 
                Error ("Skip", newChoice)
            | ConflictResolution.Overwrite | ConflictResolution.OverwriteAll -> 
                Ok newChoice
        else
            Ok rememberedChoice
    
    let createSkippedResult newChoice = 
        { SourceFile = sourceFile; DestinationFile = destinationFile; Success = true; 
          Error = None; ChecksumVerified = true; Skipped = true }, newChoice
    
    // Railway-oriented programming pipeline
    prepareDestination()
    |> Result.bind checkConflict
    |> function
        | Ok newRememberedChoice ->
            let result = Reader.run (copyFileWithVerification options retryConfig sourceFile destinationFile) deps
            result, newRememberedChoice
        | Error ("Skip", newChoice) ->
            createSkippedResult newChoice
        | Error (_, newChoice) ->
            createSkippedResult newChoice)

let private getAllFiles sourcePath recursive = Reader (fun (deps: AppDependencies) ->
    if deps.FileSystem.FileExists(sourcePath) then
        [sourcePath]
    elif deps.FileSystem.DirectoryExists(sourcePath) then
        let searchOption = if recursive then SearchOption.AllDirectories else SearchOption.TopDirectoryOnly
        deps.FileSystem.GetFiles((sourcePath, searchOption)) |> Array.toList
    else
        [])

let private getDestinationPath sourceBasePath sourceFile destinationDir = Reader (fun deps ->
    if deps.FileSystem.FileExists(sourceBasePath) then
        // Single file transfer
        destinationDir
    else
        // Directory transfer - preserve structure
        let relativePath = Reader.run (getRelativePath sourceBasePath sourceFile) deps
        let relativeDir = deps.FileSystem.GetDirectoryName(relativePath)
        if String.IsNullOrEmpty(relativeDir) then
            destinationDir
        else
            deps.FileSystem.Combine((destinationDir, relativeDir)))

let transferFiles options = Reader (fun deps ->
    let retryConfig = createRetryConfig options.RetryDelay options.Verbose
    let allFiles = Reader.run (getAllFiles options.Source options.Recursive) deps
    
    if List.isEmpty allFiles then
        if not options.Quiet then
            deps.Console.WriteLine("No files found to transfer.")
        { TotalFiles = 0; SuccessfulTransfers = 0; FailedTransfers = 0; SkippedFiles = 0; ChecksumFailures = 0 }
    else
        let progressState = createProgressState (List.length allFiles) options.Quiet options.Verbose
        let mutable currentProgress = progressState
        let mutable rememberedChoice = None
        let results = ResizeArray<TransferResult>()
        
        if not options.Quiet then
            if options.DryRun then
                deps.Console.WriteLine("Dry run mode - no files will actually be copied")
            deps.Console.WriteLine($"Transferring {List.length allFiles} file(s) using {getAlgorithmName options.ChecksumAlgorithm} checksum verification...")
        
        for sourceFile in allFiles do
            let destinationDir = Reader.run (getDestinationPath options.Source sourceFile options.Destination) deps

            currentProgress <- updateProgress deps.Console currentProgress (FileStarted (deps.FileSystem.GetFileName(sourceFile)))

            let result, newRememberedChoice = Reader.run (transferSingleFile options retryConfig sourceFile destinationDir rememberedChoice) deps
            rememberedChoice <- newRememberedChoice
            results.Add(result)

            if result.Success then
                if result.Skipped then
                    currentProgress <- updateProgress deps.Console currentProgress (FileSkipped (deps.FileSystem.GetFileName(sourceFile)))
                else
                    currentProgress <- updateProgress deps.Console currentProgress (FileCompleted (deps.FileSystem.GetFileName(sourceFile)))
            else
                let errorMsg = defaultArg result.Error "Unknown error"
                currentProgress <- updateProgress deps.Console currentProgress (FileFailed (deps.FileSystem.GetFileName(sourceFile), errorMsg))

        finishProgress deps.Console currentProgress
        
        let successful = results |> Seq.filter (fun r -> r.Success && not r.Skipped) |> Seq.length
        let failed = results |> Seq.filter (fun r -> not r.Success) |> Seq.length
        let skipped = results |> Seq.filter (fun r -> r.Skipped) |> Seq.length
        let checksumFailed = results |> Seq.filter (fun r -> not r.ChecksumVerified && not r.Success) |> Seq.length
        
        if not options.Quiet then
            deps.Console.WriteLine("")
            deps.Console.WriteLine("Transfer Summary:")
            deps.Console.WriteLine($"  Total files: {List.length allFiles}")
            deps.Console.WriteLine($"  Successful: {successful}")
            deps.Console.WriteLine($"  Failed: {failed}")
            deps.Console.WriteLine($"  Skipped: {skipped}")
            if checksumFailed > 0 then
                deps.Console.WriteLine($"  Checksum failures: {checksumFailed}")
            
            if options.Verbose && failed > 0 then
                deps.Console.WriteLine("")
                deps.Console.WriteLine("Failed transfers:")
                for result in results |> Seq.filter (fun r -> not r.Success) do
                    let error = defaultArg result.Error "Unknown error"
                    deps.Console.WriteLine($"  {result.SourceFile}: {error}")
        
        { TotalFiles = List.length allFiles; SuccessfulTransfers = successful; 
          FailedTransfers = failed; SkippedFiles = skipped; ChecksumFailures = checksumFailed })