module TestHelpers

open System
open System.Collections.Generic
open Dependencies
open Options

// Mock implementations for testing
type MockFileSystem(files: Dictionary<string, byte[]>, directories: HashSet<string>) =
    let mutable files = files
    let mutable directories = directories
    
    interface IFileSystem with
        member _.FileExists(path) = files.ContainsKey(path)
        member _.DirectoryExists(path) = directories.Contains(path)
        member _.ReadAllBytes(path) = 
            if files.ContainsKey(path) then files.[path]
            else failwith $"File not found: {path}"
        member _.CopyFile(source, dest, overwrite) = 
            if files.ContainsKey(source) then
                if not overwrite && files.ContainsKey(dest) then
                    failwith "File already exists"
                files.[dest] <- files.[source]
        member _.CreateDirectory(path) = directories.Add(path) |> ignore
        member _.GetFiles(path, searchOption) = 
            files.Keys 
            |> Seq.filter (fun f -> f.StartsWith(path))
            |> Seq.toArray
        member _.GetFileName(path) = System.IO.Path.GetFileName(path)
        member _.Combine(path1, path2) = System.IO.Path.Combine(path1, path2)
        member _.GetDirectoryName(path) = System.IO.Path.GetDirectoryName(path)

type MockConsole() =
    let mutable inputs = Queue<string>()
    let mutable outputs = ResizeArray<string>()
    let mutable errors = ResizeArray<string>()
    
    member _.AddInput(input: string) = inputs.Enqueue(input)
    member _.GetOutputs() = outputs.ToArray()
    member _.GetErrors() = errors.ToArray()
    member _.Clear() = 
        inputs.Clear()
        outputs.Clear()
        errors.Clear()
    
    interface IConsole with
        member _.ReadLine() = 
            if inputs.Count > 0 then inputs.Dequeue()
            else ""
        member _.Write(text) = outputs.Add(text)
        member _.WriteLine(text) = outputs.Add(text + "\n")
        member _.WriteError(text) = errors.Add(text)

type MockCrypto() =
    interface ICrypto with
        member _.ComputeHash(algorithm, data) =
            // Simple mock hash based on data length and algorithm
            let algorithmSuffix = 
                match algorithm with
                | ChecksumAlgorithm.MD5 -> "md5"
                | ChecksumAlgorithm.SHA1 -> "sha1"
                | ChecksumAlgorithm.SHA256 -> "sha256"
                | ChecksumAlgorithm.SHA512 -> "sha512"
                | _ -> "unknown"
            
            $"mock-hash-{data.Length}-{algorithmSuffix}"

type MockTime() =
    let mutable currentTime = DateTime(2023, 1, 1)
    let mutable sleepCalls = ResizeArray<int>()
    
    member _.SetTime(time: DateTime) = currentTime <- time
    member _.GetSleepCalls() = sleepCalls.ToArray()
    member _.ClearSleepCalls() = sleepCalls.Clear()
    
    interface ITime with
        member _.Now = currentTime
        member _.Sleep(ms) = sleepCalls.Add(ms)

// Helper functions for creating test dependencies
let createMockFileSystem files directories = 
    MockFileSystem(files, directories)

let createTestDependencies (fileSystem: IFileSystem) (console: IConsole) (crypto: ICrypto) (time: ITime) = {
    FileSystem = fileSystem
    Console = console
    Crypto = crypto
    Time = time
}

let createDefaultTestDependencies () =
    let files = Dictionary<string, byte[]>()
    let directories = HashSet<string>()
    directories.Add("C:\\") |> ignore
    
    {
        FileSystem = createMockFileSystem files directories :> IFileSystem
        Console = MockConsole() :> IConsole
        Crypto = MockCrypto() :> ICrypto
        Time = MockTime() :> ITime
    }