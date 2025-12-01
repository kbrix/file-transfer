module UserInteractionTests

open NUnit.Framework
open TestHelpers
open UserInteraction
open Options
open Dependencies

[<TestFixture>]
type UserInteractionTests() =
    
    [<Test>]
    member _.``promptForOverwrite should return Overwrite for 'o' input``() =
        // Arrange
        let mockConsole = MockConsole()
        mockConsole.AddInput("o")
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with Console = mockConsole :> IConsole }
        
        // Act
        let result = Reader.run (promptForOverwrite "source.txt" "dest.txt") testDeps
        
        // Assert
        Assert.AreEqual(Overwrite, result.Resolution)
        Assert.AreEqual(false, result.RememberChoice)

    [<Test>]
    member _.``promptForOverwrite should return Skip for 's' input``() =
        // Arrange
        let mockConsole = MockConsole()
        mockConsole.AddInput("s")
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with Console = mockConsole :> IConsole }
        
        // Act
        let result = Reader.run (promptForOverwrite "source.txt" "dest.txt") testDeps
        
        // Assert
        Assert.AreEqual(Skip, result.Resolution)
        Assert.AreEqual(false, result.RememberChoice)

    [<Test>]
    member _.``promptForOverwrite should return OverwriteAll for 'O' input``() =
        // Arrange
        let mockConsole = MockConsole()
        mockConsole.AddInput("O")
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with Console = mockConsole :> IConsole }
        
        // Act
        let result = Reader.run (promptForOverwrite "source.txt" "dest.txt") testDeps
        
        // Assert
        Assert.AreEqual(OverwriteAll, result.Resolution)
        Assert.AreEqual(true, result.RememberChoice)

    [<Test>]
    member _.``promptForOverwrite should return SkipAll for 'S' input``() =
        // Arrange
        let mockConsole = MockConsole()
        mockConsole.AddInput("S")
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with Console = mockConsole :> IConsole }
        
        // Act
        let result = Reader.run (promptForOverwrite "source.txt" "dest.txt") testDeps
        
        // Assert
        Assert.AreEqual(SkipAll, result.Resolution)
        Assert.AreEqual(true, result.RememberChoice)

    [<Test>]
    member _.``promptForOverwrite should retry on invalid input``() =
        // Arrange
        let mockConsole = MockConsole()
        mockConsole.AddInput("invalid")
        mockConsole.AddInput("o")
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with Console = mockConsole :> IConsole }
        
        // Act
        let result = Reader.run (promptForOverwrite "source.txt" "dest.txt") testDeps
        
        // Assert
        Assert.AreEqual(Overwrite, result.Resolution)
        let outputs = mockConsole.GetOutputs()
        Assert.IsTrue(outputs |> Array.exists (fun s -> s.Contains("Invalid choice")))

    [<Test>]
    member _.``resolveConflict should return remembered OverwriteAll choice``() =
        // Arrange
        let deps = createDefaultTestDependencies()
        
        // Act
        let result = Reader.run (resolveConflict OverwriteMode.Prompt "source.txt" "dest.txt" (Some ConflictResolution.OverwriteAll)) deps
        
        // Assert
        Assert.AreEqual(Overwrite, result)

    [<Test>]
    member _.``resolveConflict should return remembered SkipAll choice``() =
        // Arrange
        let deps = createDefaultTestDependencies()
        
        // Act
        let result = Reader.run (resolveConflict OverwriteMode.Prompt "source.txt" "dest.txt" (Some ConflictResolution.SkipAll)) deps
        
        // Assert
        Assert.AreEqual(Skip, result)

    [<Test>]
    member _.``resolveConflict should return Skip for Skip mode``() =
        // Arrange
        let deps = createDefaultTestDependencies()
        
        // Act
        let result = Reader.run (resolveConflict OverwriteMode.Skip "source.txt" "dest.txt" None) deps
        
        // Assert
        Assert.AreEqual(Skip, result)

    [<Test>]
    member _.``resolveConflict should return Overwrite for Overwrite mode``() =
        // Arrange
        let deps = createDefaultTestDependencies()
        
        // Act
        let result = Reader.run (resolveConflict OverwriteMode.Overwrite "source.txt" "dest.txt" None) deps
        
        // Assert
        Assert.AreEqual(Overwrite, result)

    [<Test>]
    member _.``shouldRememberChoice should return true for AllPrompt with OverwriteAll``() =
        // Act & Assert
        Assert.IsTrue(shouldRememberChoice OverwriteMode.AllPrompt ConflictResolution.OverwriteAll)
        Assert.IsTrue(shouldRememberChoice OverwriteMode.AllPrompt ConflictResolution.SkipAll)
        Assert.IsFalse(shouldRememberChoice OverwriteMode.AllPrompt ConflictResolution.Overwrite)
        Assert.IsFalse(shouldRememberChoice OverwriteMode.AllPrompt ConflictResolution.Skip)

    [<Test>]
    member _.``shouldRememberChoice should return false for other modes``() =
        // Act & Assert
        Assert.IsFalse(shouldRememberChoice OverwriteMode.Prompt ConflictResolution.OverwriteAll)
        Assert.IsFalse(shouldRememberChoice OverwriteMode.Skip ConflictResolution.OverwriteAll)