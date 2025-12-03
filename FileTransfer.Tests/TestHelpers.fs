module TestHelpers

open System
open System.Collections.Generic
open System.IO
open Dependencies
open Options

// Mock implementations for testing
type MockFileSystem(files: Dictionary<string, byte[]>, directories: HashSet<string>) =
    let mutable files = files
    let mutable directories = directories

    // Normalize path separators for cross-platform compatibility
    let normalizePath (path: string) =
        if String.IsNullOrEmpty(path) then path
        else path.Replace('\\', '/').Replace("//", "/")

    interface IFileSystem with
        member _.FileExists(path) = files.ContainsKey(normalizePath path)
        member _.DirectoryExists(path) = directories.Contains(normalizePath path)
        member _.ReadAllBytes(path) =
            let normalized = normalizePath path
            if files.ContainsKey(normalized) then files.[normalized]
            else failwith $"File not found: {path}"
        member _.OpenFileStream(path) =
            let normalized = normalizePath path
            if files.ContainsKey(normalized) then
                new MemoryStream(files.[normalized]) :> Stream
            else
                failwith $"File not found: {path}"
        member _.CopyFile(source, dest, overwrite) =
            let normalizedSource = normalizePath source
            let normalizedDest = normalizePath dest
            if files.ContainsKey(normalizedSource) then
                if not overwrite && files.ContainsKey(normalizedDest) then
                    failwith "File already exists"
                files.[normalizedDest] <- files.[normalizedSource]
        member _.CreateDirectory(path) = directories.Add(normalizePath path) |> ignore
        member _.GetFiles(path, searchOption) =
            let normalized = normalizePath path
            files.Keys
            |> Seq.filter (fun f -> f.StartsWith(normalized))
            |> Seq.toArray
        member _.GetFileName(path) = Path.GetFileName(path)
        member _.Combine(path1, path2) = normalizePath (Path.Combine(path1, path2))
        member _.GetDirectoryName(path) = Path.GetDirectoryName(path)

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

        member _.ComputeHashStream(algorithm, stream) =
            // Read stream to get length for mock hash
            let mutable totalBytes = 0L
            let buffer = Array.zeroCreate<byte> 4096
            let mutable bytesRead = stream.Read(buffer, 0, buffer.Length)
            while bytesRead > 0 do
                totalBytes <- totalBytes + int64 bytesRead
                bytesRead <- stream.Read(buffer, 0, buffer.Length)

            let algorithmSuffix =
                match algorithm with
                | ChecksumAlgorithm.MD5 -> "md5"
                | ChecksumAlgorithm.SHA1 -> "sha1"
                | ChecksumAlgorithm.SHA256 -> "sha256"
                | ChecksumAlgorithm.SHA512 -> "sha512"
                | _ -> "unknown"

            $"mock-hash-{totalBytes}-{algorithmSuffix}"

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
let createMockFileSystem (files: Dictionary<string, byte[]>) (directories: HashSet<string>) =
    // Normalize all paths in the input collections
    let normalizePath (path: string) =
        if String.IsNullOrEmpty(path) then path
        else path.Replace('\\', '/').Replace("//", "/")

    let normalizedFiles = Dictionary<string, byte[]>()
    for kvp in files do
        normalizedFiles.[normalizePath kvp.Key] <- kvp.Value

    let normalizedDirs = HashSet<string>()
    for dir in directories do
        normalizedDirs.Add(normalizePath dir) |> ignore

    MockFileSystem(normalizedFiles, normalizedDirs)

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