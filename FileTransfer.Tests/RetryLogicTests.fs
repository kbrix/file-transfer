module RetryLogicTests

open NUnit.Framework
open TestHelpers
open RetryLogic
open Dependencies

[<TestFixture>]
type RetryLogicTests() =
    
    [<Test>]
    member _.``executeWithRetry should return Success on first attempt when operation succeeds``() =
        // Arrange
        let config = createRetryConfig 100 false
        let deps = createDefaultTestDependencies()
        let mutable callCount = 0
        let operation () = 
            callCount <- callCount + 1
            "success"
        
        // Act
        let result = Reader.run (executeWithRetry config "test operation" operation) deps
        
        // Assert
        Assert.AreEqual(Success "success", result)
        Assert.AreEqual(1, callCount)

    [<Test>]
    member _.``executeWithRetry should retry once and then succeed``() =
        // Arrange
        let config = createRetryConfig 50 false
        let deps = createDefaultTestDependencies()
        let mutable callCount = 0
        let operation () = 
            callCount <- callCount + 1
            if callCount = 1 then failwith "First attempt fails"
            "success"
        
        // Act
        let result = Reader.run (executeWithRetry config "test operation" operation) deps
        
        // Assert
        Assert.AreEqual(Success "success", result)
        Assert.AreEqual(2, callCount)

    [<Test>]
    member _.``executeWithRetry should fail after max attempts``() =
        // Arrange
        let config = createRetryConfig 10 false
        let deps = createDefaultTestDependencies()
        let mutable callCount = 0
        let operation () = 
            callCount <- callCount + 1
            failwith "Always fails"
        
        // Act
        let result = Reader.run (executeWithRetry config "test operation" operation) deps
        
        // Assert
        match result with
        | Failed message -> Assert.AreEqual("Always fails", message)
        | Success _ -> Assert.Fail("Expected failure")
        Assert.AreEqual(2, callCount)  // Original + 1 retry

    [<Test>]
    member _.``executeWithRetry should sleep between retries``() =
        // Arrange
        let config = createRetryConfig 100 false
        let mockTime = MockTime()
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with Time = mockTime :> ITime }
        let mutable callCount = 0
        let operation () = 
            callCount <- callCount + 1
            if callCount = 1 then failwith "First attempt fails"
            "success"
        
        // Act
        let result = Reader.run (executeWithRetry config "test operation" operation) testDeps
        
        // Assert
        Assert.AreEqual(Success "success", result)
        let sleepCalls = mockTime.GetSleepCalls()
        Assert.AreEqual(1, sleepCalls.Length)
        Assert.AreEqual(100, sleepCalls.[0])

    [<Test>]
    member _.``executeWithRetry should log retry attempts when verbose``() =
        // Arrange
        let config = createRetryConfig 50 true
        let mockConsole = MockConsole()
        let deps = createDefaultTestDependencies()
        let testDeps = { deps with Console = mockConsole :> IConsole }
        let mutable callCount = 0
        let operation () = 
            callCount <- callCount + 1
            if callCount = 1 then failwith "First attempt fails"
            "success"
        
        // Act
        let result = Reader.run (executeWithRetry config "test operation" operation) testDeps
        
        // Assert
        Assert.AreEqual(Success "success", result)
        let errors = mockConsole.GetErrors()
        Assert.AreEqual(1, errors.Length)
        Assert.IsTrue(errors.[0].Contains("Retry attempt"))
        Assert.IsTrue(errors.[0].Contains("test operation"))

    [<Test>]
    member _.``createRetryConfig should set correct defaults``() =
        // Act
        let config = createRetryConfig 200 true
        
        // Assert
        Assert.AreEqual(2, config.MaxAttempts)
        Assert.AreEqual(200, config.DelayMs)
        Assert.AreEqual(true, config.Verbose)