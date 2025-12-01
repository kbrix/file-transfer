module ChecksumTests

open NUnit.Framework
open System.Collections.Generic
open TestHelpers
open Checksum
open Options
open Dependencies

[<TestFixture>]
type ChecksumTests() =
    
    [<Test>]
    member _.``computeFileChecksum should return Some when file exists``() =
        // Arrange
        let files = Dictionary<string, byte[]>()
        files.["test.txt"] <- [| 1uy; 2uy; 3uy |]
        let directories = HashSet<string>()
        let deps = createDefaultTestDependencies()
        let mockFs = createMockFileSystem files directories
        let testDeps = { deps with FileSystem = mockFs :> IFileSystem }
        
        // Act
        let result = Reader.run (computeFileChecksum ChecksumAlgorithm.SHA256 "test.txt") testDeps
        
        // Assert
        Assert.IsNotNull(result)
        match result with
        | Some checksum ->
            Assert.AreEqual(ChecksumAlgorithm.SHA256, checksum.Algorithm)
            Assert.AreEqual("test.txt", checksum.FilePath)
            Assert.AreEqual("mock-hash-3-sha256", checksum.Hash)
        | None -> Assert.Fail("Expected Some result")

    [<Test>]
    member _.``computeFileChecksum should return None when file does not exist``() =
        // Arrange
        let deps = createDefaultTestDependencies()
        
        // Act
        let result = Reader.run (computeFileChecksum ChecksumAlgorithm.SHA256 "nonexistent.txt") deps
        
        // Assert
        Assert.AreEqual(None, result)

    [<Test>]
    member _.``compareChecksums should return true for identical checksums``() =
        // Arrange
        let checksum1 = {
            Algorithm = ChecksumAlgorithm.SHA256
            Hash = "abc123"
            FilePath = "file1.txt"
        }
        let checksum2 = {
            Algorithm = ChecksumAlgorithm.SHA256
            Hash = "ABC123"  // Different case
            FilePath = "file2.txt"
        }
        
        // Act & Assert
        Assert.IsTrue(compareChecksums checksum1 checksum2)

    [<Test>]
    member _.``compareChecksums should return false for different hashes``() =
        // Arrange
        let checksum1 = {
            Algorithm = ChecksumAlgorithm.SHA256
            Hash = "abc123"
            FilePath = "file1.txt"
        }
        let checksum2 = {
            Algorithm = ChecksumAlgorithm.SHA256
            Hash = "def456"
            FilePath = "file1.txt"
        }
        
        // Act & Assert
        Assert.IsFalse(compareChecksums checksum1 checksum2)

    [<Test>]
    member _.``compareChecksums should return false for different algorithms``() =
        // Arrange
        let checksum1 = {
            Algorithm = ChecksumAlgorithm.SHA256
            Hash = "abc123"
            FilePath = "file1.txt"
        }
        let checksum2 = {
            Algorithm = ChecksumAlgorithm.MD5
            Hash = "abc123"
            FilePath = "file1.txt"
        }
        
        // Act & Assert
        Assert.IsFalse(compareChecksums checksum1 checksum2)

    [<Test>]
    member _.``getAlgorithmName should return correct names``() =
        Assert.AreEqual("MD5", getAlgorithmName ChecksumAlgorithm.MD5)
        Assert.AreEqual("SHA1", getAlgorithmName ChecksumAlgorithm.SHA1)
        Assert.AreEqual("SHA256", getAlgorithmName ChecksumAlgorithm.SHA256)
        Assert.AreEqual("SHA512", getAlgorithmName ChecksumAlgorithm.SHA512)