module ProgressReporterTests

open NUnit.Framework
open ProgressReporter
open TestHelpers
open System
open Options
open Dependencies

[<TestFixture>]
type ProgressReporterTests() =

    // ========================================
    // Pure Function Tests
    // ========================================

    [<Test>]
    member _.``formatPercentage should return correct percentage for various ratios``() =
        // Use reflection to access private function
        let formatPercentageMethod =
            typeof<ProgressReporter.ProgressState>.DeclaringType.GetMethod(
                "formatPercentage",
                System.Reflection.BindingFlags.NonPublic ||| System.Reflection.BindingFlags.Static)

        let formatPercentage current total =
            formatPercentageMethod.Invoke(null, [| box current; box total |]) :?> string

        // Test 0% (0 out of 10)
        let result1 = formatPercentage 0 10
        Assert.AreEqual("0.00", result1)

        // Test 50% (5 out of 10)
        let result2 = formatPercentage 5 10
        Assert.AreEqual("50.00", result2)

        // Test 100% (10 out of 10)
        let result3 = formatPercentage 10 10
        Assert.AreEqual("100.00", result3)

        // Test fractional percentage (1 out of 3)
        let result4 = formatPercentage 1 3
        Assert.AreEqual("33.33", result4)

    [<Test>]
    member _.``formatPercentage should handle edge case of zero total``() =
        let formatPercentageMethod =
            typeof<ProgressReporter.ProgressState>.DeclaringType.GetMethod(
                "formatPercentage",
                System.Reflection.BindingFlags.NonPublic ||| System.Reflection.BindingFlags.Static)

        let formatPercentage current total =
            formatPercentageMethod.Invoke(null, [| box current; box total |]) :?> string

        let result = formatPercentage 0 0
        Assert.AreEqual("0.00", result)

    [<Test>]
    member _.``formatElapsedTime should format time less than 1 hour as MM:SS``() =
        let formatElapsedTimeMethod =
            typeof<ProgressReporter.ProgressState>.DeclaringType.GetMethod(
                "formatElapsedTime",
                System.Reflection.BindingFlags.NonPublic ||| System.Reflection.BindingFlags.Static)

        let formatElapsedTime (elapsed: TimeSpan) =
            formatElapsedTimeMethod.Invoke(null, [| box elapsed |]) :?> string

        // Test 5 minutes 30 seconds
        let elapsed1 = TimeSpan(0, 5, 30)
        let result1 = formatElapsedTime elapsed1
        Assert.AreEqual("05:30", result1)

        // Test 0 minutes 5 seconds
        let elapsed2 = TimeSpan(0, 0, 5)
        let result2 = formatElapsedTime elapsed2
        Assert.AreEqual("00:05", result2)

    [<Test>]
    member _.``formatElapsedTime should format time >= 1 hour as HH:MM:SS``() =
        let formatElapsedTimeMethod =
            typeof<ProgressReporter.ProgressState>.DeclaringType.GetMethod(
                "formatElapsedTime",
                System.Reflection.BindingFlags.NonPublic ||| System.Reflection.BindingFlags.Static)

        let formatElapsedTime (elapsed: TimeSpan) =
            formatElapsedTimeMethod.Invoke(null, [| box elapsed |]) :?> string

        // Test 1 hour 15 minutes 30 seconds
        let elapsed1 = TimeSpan(1, 15, 30)
        let result1 = formatElapsedTime elapsed1
        Assert.AreEqual("01:15:30", result1)

        // Test 2 hours 5 minutes 5 seconds
        let elapsed2 = TimeSpan(2, 5, 5)
        let result2 = formatElapsedTime elapsed2
        Assert.AreEqual("02:05:05", result2)

    [<Test>]
    member _.``truncateFilename should not truncate short filenames``() =
        let truncateFilenameMethod =
            typeof<ProgressReporter.ProgressState>.DeclaringType.GetMethod(
                "truncateFilename",
                System.Reflection.BindingFlags.NonPublic ||| System.Reflection.BindingFlags.Static)

        let truncateFilename (filename: string) maxLength =
            truncateFilenameMethod.Invoke(null, [| box filename; box maxLength |]) :?> string

        let shortFile = "short.txt"
        let result = truncateFilename shortFile 50
        Assert.AreEqual(shortFile, result)

    [<Test>]
    member _.``truncateFilename should truncate long filenames with ellipsis``() =
        let truncateFilenameMethod =
            typeof<ProgressReporter.ProgressState>.DeclaringType.GetMethod(
                "truncateFilename",
                System.Reflection.BindingFlags.NonPublic ||| System.Reflection.BindingFlags.Static)

        let truncateFilename (filename: string) maxLength =
            truncateFilenameMethod.Invoke(null, [| box filename; box maxLength |]) :?> string

        let longFile = "This is a very long filename that definitely needs to be truncated for display purposes.txt"
        let maxLength = 50
        let result = truncateFilename longFile maxLength

        // Should contain "..."
        StringAssert.Contains("...", result)

        // Should be exactly maxLength characters
        Assert.AreEqual(maxLength, result.Length)

        // Should preserve the extension
        StringAssert.Contains(".txt", result)

    // ========================================
    // Status Label Alignment Tests
    // ========================================

    [<Test>]
    member _.``updateProgress with FileStarted should output with correct label alignment``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = createProgressState 5 false true
        let update = FileStarted "test.txt"

        // Act
        let newState = updateProgress (mockConsole :> IConsole) state update

        // Assert
        let outputs = mockConsole.GetOutputs()
        Assert.Greater(outputs.Length, 0)
        StringAssert.Contains("Starting:  test.txt", outputs.[0])

    [<Test>]
    member _.``updateProgress with FileCompleted should output with correct label alignment``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = createProgressState 5 false true
        let update = FileCompleted "test.txt"

        // Act
        let newState = updateProgress (mockConsole :> IConsole) state update

        // Assert
        let outputs = mockConsole.GetOutputs()
        Assert.Greater(outputs.Length, 0)
        StringAssert.Contains("Completed: test.txt", outputs.[0])

    [<Test>]
    member _.``updateProgress with FileSkipped should output with correct label alignment``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = createProgressState 5 false true
        let update = FileSkipped "test.txt"

        // Act
        let newState = updateProgress (mockConsole :> IConsole) state update

        // Assert
        let outputs = mockConsole.GetOutputs()
        Assert.Greater(outputs.Length, 0)
        StringAssert.Contains("Skipped:   test.txt", outputs.[0])

    [<Test>]
    member _.``updateProgress with FileFailed should output error with proper indentation``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = createProgressState 5 false true
        let update = FileFailed ("test.txt", "Access denied")

        // Act
        let newState = updateProgress (mockConsole :> IConsole) state update

        // Assert
        let errors = mockConsole.GetErrors()
        Assert.AreEqual(2, errors.Length)
        StringAssert.Contains("Failed:    test.txt", errors.[0])
        StringAssert.Contains("           Error: Access denied", errors.[1])

    // ========================================
    // State Transition Tests
    // ========================================

    [<Test>]
    member _.``updateProgress with FileStarted should update CurrentFile in state``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = createProgressState 5 false false
        let update = FileStarted "newfile.txt"

        // Act
        let newState = updateProgress (mockConsole :> IConsole) state update

        // Assert
        Assert.AreEqual(Some "newfile.txt", newState.CurrentFile)
        Assert.AreEqual(0, newState.Current)

    [<Test>]
    member _.``updateProgress with FileCompleted should increment Current and clear CurrentFile``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = { (createProgressState 5 false false) with CurrentFile = Some "test.txt" }
        let update = FileCompleted "test.txt"

        // Act
        let newState = updateProgress (mockConsole :> IConsole) state update

        // Assert
        Assert.AreEqual(1, newState.Current)
        Assert.AreEqual(None, newState.CurrentFile)

    [<Test>]
    member _.``updateProgress with FileFailed should increment Current and write to stderr``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = createProgressState 5 false false
        let update = FileFailed ("test.txt", "Some error")

        // Act
        let newState = updateProgress (mockConsole :> IConsole) state update

        // Assert
        Assert.AreEqual(1, newState.Current)
        Assert.AreEqual(None, newState.CurrentFile)

        let errors = mockConsole.GetErrors()
        Assert.AreEqual(2, errors.Length)
        StringAssert.Contains("Failed:", errors.[0])
        StringAssert.Contains("Error:", errors.[1])

    // ========================================
    // Display Mode Tests
    // ========================================

    [<Test>]
    member _.``updateProgress in verbose mode should show all status updates``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = createProgressState 3 false true // verbose=true

        // Act - process different updates
        let state1 = updateProgress (mockConsole :> IConsole) state (FileStarted "file1.txt")
        let state2 = updateProgress (mockConsole :> IConsole) state1 (FileCompleted "file1.txt")
        let state3 = updateProgress (mockConsole :> IConsole) state2 (FileSkipped "file2.txt")

        // Assert
        let outputs = mockConsole.GetOutputs()
        // Should have output for Starting, Completed, and Skipped
        Assert.IsTrue(outputs |> Array.exists (fun o -> o.Contains("Starting:")))
        Assert.IsTrue(outputs |> Array.exists (fun o -> o.Contains("Completed:")))
        Assert.IsTrue(outputs |> Array.exists (fun o -> o.Contains("Skipped:")))

    [<Test>]
    member _.``updateProgress in quiet mode should suppress all messages``() =
        // Arrange
        let mockConsole = MockConsole()
        let state = createProgressState 3 true false // quiet=true

        // Act - process different updates
        let state1 = updateProgress (mockConsole :> IConsole) state (FileStarted "file1.txt")
        let state2 = updateProgress (mockConsole :> IConsole) state1 (FileCompleted "file1.txt")
        let state3 = updateProgress (mockConsole :> IConsole) state2 (FileFailed ("file2.txt", "Error"))

        // Assert
        let outputs = mockConsole.GetOutputs()
        // Should NOT have output for Starting or Completed in quiet mode
        Assert.IsFalse(outputs |> Array.exists (fun o -> o.Contains("Starting:")))
        Assert.IsFalse(outputs |> Array.exists (fun o -> o.Contains("Completed:")))

        // In quiet mode, even errors are suppressed from progress updates
        let errors = mockConsole.GetErrors()
        Assert.IsFalse(errors |> Array.exists (fun e -> e.Contains("Failed:")))
