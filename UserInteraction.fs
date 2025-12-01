module UserInteraction

open System
open Options
open Dependencies

type ConflictResolution =
    | Overwrite
    | Skip
    | OverwriteAll
    | SkipAll

type UserChoice = {
    Resolution: ConflictResolution
    RememberChoice: bool
}

let promptForOverwrite sourceFile destinationFile = Reader (fun (deps: AppDependencies) ->
    let displayFileInfo filePath =
        if deps.FileSystem.FileExists(filePath) then
            // For real implementation, we'd need file info in dependencies
            deps.Console.WriteLine($"  File: {filePath}")
        else
            deps.Console.WriteLine("  File does not exist")

    let rec getValidChoice () =
        match deps.Console.ReadLine() with
        | null -> getValidChoice()
        | input when input.Trim() = "O" -> 
            { Resolution = OverwriteAll; RememberChoice = true }
        | input when input.Trim() = "S" -> 
            { Resolution = SkipAll; RememberChoice = true }
        | input when input.Trim().ToLower() = "o" -> 
            { Resolution = Overwrite; RememberChoice = false }
        | input when input.Trim().ToLower() = "s" -> 
            { Resolution = Skip; RememberChoice = false }
        | _ ->
            deps.Console.Write("Invalid choice. Please enter 'o', 's', 'O', or 'S': ")
            getValidChoice()

    deps.Console.WriteLine("")
    deps.Console.WriteLine("File conflict detected:")
    deps.Console.WriteLine($"Source: {sourceFile}")
    displayFileInfo sourceFile
    deps.Console.WriteLine($"Destination: {destinationFile}")
    displayFileInfo destinationFile
    deps.Console.WriteLine("")
    deps.Console.WriteLine("Choose an action:")
    deps.Console.WriteLine("  [o] Overwrite the destination file")
    deps.Console.WriteLine("  [s] Skip this file")
    deps.Console.WriteLine("  [O] Overwrite all remaining files")
    deps.Console.WriteLine("  [S] Skip all remaining files")
    deps.Console.Write("Your choice [o/s/O/S]: ")

    getValidChoice())

let resolveConflict overwriteMode sourceFile destinationFile rememberedChoice = Reader (fun deps ->
    match rememberedChoice with
    | Some ConflictResolution.OverwriteAll -> Overwrite
    | Some ConflictResolution.SkipAll -> Skip
    | Some _ | None ->
        match overwriteMode with
        | OverwriteMode.Prompt -> 
            let choice = Reader.run (promptForOverwrite sourceFile destinationFile) deps
            choice.Resolution
        | OverwriteMode.Skip -> Skip
        | OverwriteMode.Overwrite -> Overwrite
        | OverwriteMode.AllPrompt ->
            let choice = Reader.run (promptForOverwrite sourceFile destinationFile) deps
            choice.Resolution
        | OverwriteMode.AllSkip -> Skip
        | OverwriteMode.AllOverwrite -> Overwrite
        | _ -> Skip)

let shouldRememberChoice overwriteMode choice =
    match overwriteMode with
    | OverwriteMode.AllPrompt -> 
        match choice with
        | ConflictResolution.OverwriteAll | ConflictResolution.SkipAll -> true
        | _ -> false
    | _ -> false