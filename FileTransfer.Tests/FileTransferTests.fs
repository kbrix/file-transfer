module FileTransferTests

open NUnit.Framework
open System.Collections.Generic
open TestHelpers
open FileTransfer
open Options
open Dependencies

[<TestFixture>]
type FileTransferTests() =
    
    [<Test>]
    member _.``transferFiles should return summary with zero files when source does not exist``() =
        // Arrange
        let options = {
            Source = "nonexistent.txt"
            Destination = "C:\\dest"
            Recursive = false
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256
            Verbose = false
            Quiet = false
            DryRun = false
            RetryDelay = 100
            OverwriteMode = OverwriteMode.Prompt
        }
        let deps = createDefaultTestDependencies()
        
        // Act
        let result = Reader.run (transferFiles options) deps
        
        // Assert
        Assert.AreEqual(0, result.TotalFiles)
        Assert.AreEqual(0, result.SuccessfulTransfers)
        Assert.AreEqual(0, result.FailedTransfers)
        Assert.AreEqual(0, result.SkippedFiles)

    [<Test>]
    member _.``transferFiles should successfully copy single file``() =
        // Arrange
        let files = Dictionary<string, byte[]>()
        files.["source.txt"] <- [| 1uy; 2uy; 3uy |]
        let directories = HashSet<string>()
        directories.Add("C:\\") |> ignore
        directories.Add("C:\\dest") |> ignore
        
        let mockFs = createMockFileSystem files directories
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with FileSystem = mockFs :> IFileSystem }
        
        let options = {
            Source = "source.txt"
            Destination = "C:\\dest"
            Recursive = false
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256
            Verbose = false
            Quiet = true  // Suppress output for test
            DryRun = false
            RetryDelay = 100
            OverwriteMode = OverwriteMode.Overwrite
        }
        
        // Act
        let result = Reader.run (transferFiles options) testDeps
        
        // Assert
        Assert.AreEqual(1, result.TotalFiles)
        Assert.AreEqual(1, result.SuccessfulTransfers)
        Assert.AreEqual(0, result.FailedTransfers)
        Assert.AreEqual(0, result.SkippedFiles)
        Assert.AreEqual(0, result.ChecksumFailures)

    [<Test>]
    member _.``transferFiles should handle dry run mode``() =
        // Arrange
        let files = Dictionary<string, byte[]>()
        files.["source.txt"] <- [| 1uy; 2uy; 3uy |]
        let directories = HashSet<string>()
        directories.Add("C:\\") |> ignore
        directories.Add("C:\\dest") |> ignore
        
        let mockFs = createMockFileSystem files directories
        let mockConsole = MockConsole()
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with FileSystem = mockFs :> IFileSystem; Console = mockConsole :> IConsole }
        
        let options = {
            Source = "source.txt"
            Destination = "C:\\dest"
            Recursive = false
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256
            Verbose = false
            Quiet = false
            DryRun = true
            RetryDelay = 100
            OverwriteMode = OverwriteMode.Overwrite
        }
        
        // Act
        let result = Reader.run (transferFiles options) testDeps
        
        // Assert
        Assert.AreEqual(1, result.SuccessfulTransfers)
        let outputs = mockConsole.GetOutputs()
        Assert.IsTrue(outputs |> Array.exists (fun s -> s.Contains("Dry run mode")))

    [<Test>]
    member _.``transferFiles should skip files when overwrite mode is Skip``() =
        // Arrange
        let files = Dictionary<string, byte[]>()
        files.["source.txt"] <- [| 1uy; 2uy; 3uy |]
        files.["C:\\dest\\source.txt"] <- [| 4uy; 5uy; 6uy |] // Destination already exists
        let directories = HashSet<string>()
        directories.Add("C:\\") |> ignore
        directories.Add("C:\\dest") |> ignore
        
        let mockFs = createMockFileSystem files directories
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with FileSystem = mockFs :> IFileSystem }
        
        let options = {
            Source = "source.txt"
            Destination = "C:\\dest"
            Recursive = false
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256
            Verbose = false
            Quiet = true
            DryRun = false
            RetryDelay = 100
            OverwriteMode = OverwriteMode.Skip
        }
        
        // Act
        let result = Reader.run (transferFiles options) testDeps
        
        // Assert
        Assert.AreEqual(1, result.TotalFiles)
        Assert.AreEqual(0, result.SuccessfulTransfers)
        Assert.AreEqual(1, result.SkippedFiles)
        Assert.AreEqual(0, result.FailedTransfers)

    [<Test>]
    member _.``transferFiles should handle directory with recursive option``() =
        // Arrange
        let files = Dictionary<string, byte[]>()
        files.["C:\\source\\file1.txt"] <- [| 1uy; 2uy; 3uy |]
        files.["C:\\source\\sub\\file2.txt"] <- [| 4uy; 5uy; 6uy |]
        let directories = HashSet<string>()
        directories.Add("C:\\") |> ignore
        directories.Add("C:\\source") |> ignore
        directories.Add("C:\\dest") |> ignore
        
        let mockFs = createMockFileSystem files directories
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with FileSystem = mockFs :> IFileSystem }
        
        let options = {
            Source = "C:\\source"
            Destination = "C:\\dest"
            Recursive = true
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256
            Verbose = false
            Quiet = true
            DryRun = false
            RetryDelay = 100
            OverwriteMode = OverwriteMode.Overwrite
        }
        
        // Act
        let result = Reader.run (transferFiles options) testDeps
        
        // Assert
        Assert.AreEqual(2, result.TotalFiles)
        Assert.AreEqual(2, result.SuccessfulTransfers)
        Assert.AreEqual(0, result.FailedTransfers)

    [<Test>]
    member _.``transferFiles should show verbose output when enabled``() =
        // Arrange
        let files = Dictionary<string, byte[]>()
        files.["source.txt"] <- [| 1uy; 2uy; 3uy |]
        let directories = HashSet<string>()
        directories.Add("C:\\") |> ignore
        directories.Add("C:\\dest") |> ignore
        
        let mockFs = createMockFileSystem files directories
        let mockConsole = MockConsole()
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with FileSystem = mockFs :> IFileSystem; Console = mockConsole :> IConsole }
        
        let options = {
            Source = "source.txt"
            Destination = "C:\\dest"
            Recursive = false
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256
            Verbose = true
            Quiet = false
            DryRun = false
            RetryDelay = 100
            OverwriteMode = OverwriteMode.Overwrite
        }
        
        // Act
        let result = Reader.run (transferFiles options) testDeps
        
        // Assert
        Assert.AreEqual(1, result.SuccessfulTransfers)
        let outputs = mockConsole.GetOutputs()
        Assert.IsTrue(outputs |> Array.exists (fun s -> s.Contains("checksum verification")))