# File Transfer Utility - AI Assistant Documentation

## Overview
This is an F# console application for transferring files with checksum verification and retry logic. The utility can copy individual files or recursively copy entire directories while preserving structure.

## Architecture

### Main Project (FileTransfer.fsproj)
- **Program.fs**: Main entry point, argument parsing orchestration
- **Options.fs**: Command line argument definitions using CommandLineParser
- **Dependencies.fs**: Reader monad implementation and dependency abstractions
- **FileTransfer.fs**: Core file copying logic with directory handling
- **Checksum.fs**: Multi-algorithm checksum calculation and verification
- **RetryLogic.fs**: Retry mechanism for failed operations
- **UserInteraction.fs**: File conflict resolution prompts
- **ProgressReporter.fs**: Progress tracking and display

### Test Project (FileTransfer.Tests/)
- **TestHelpers.fs**: Mock implementations and test utilities
- **ChecksumTests.fs**: Unit tests for checksum functionality
- **RetryLogicTests.fs**: Unit tests for retry mechanism
- **UserInteractionTests.fs**: Unit tests for user interaction logic
- **FileTransferTests.fs**: Unit tests for main file transfer operations

### Key Features
- **Command Line Arguments**: Full argument parsing with help text
- **Checksum Verification**: Supports MD5, SHA1, SHA256 (default), SHA512
- **Directory Handling**: Preserves structure, creates missing directories
- **Conflict Resolution**: Interactive prompts for existing files
- **Retry Logic**: Configurable retry delays (default 200ms)
- **Progress Tracking**: "x out of y (abc.df%)" format
- **Operating Modes**: Verbose, quiet, and dry-run modes
- **Error Handling**: Continues on failures, provides summary

## Command Line Interface
```
filetransfer.exe --source "path" --destination "path" [options]

Options:
  --source          Source file or directory (required)
  --destination     Destination directory (required)
  --recursive       Process directories recursively
  --checksum        Algorithm: md5|sha1|sha256|sha512 (default: sha256)
  --verbose         Detailed output
  --quiet           Minimal output
  --dry             Simulate without copying
  --retry-delay     Retry delay in ms (default: 200)
  --overwrite       Conflict handling: prompt|skip|overwrite|all-prompt|all-skip|all-overwrite
```

## Dependencies
- **Main Project**: CommandLineParser NuGet package for argument parsing
- **Test Project**: NUnit, FsUnit for testing framework, plus all main project dependencies

## Testing and Building
- Build solution: `dotnet build FileTransfer.sln`
- Build main project only: `dotnet build FileTransfer/FileTransfer.fsproj`
- Run application: `dotnet run --project FileTransfer/FileTransfer.fsproj -- [options]`
- Run tests: `dotnet test FileTransfer.Tests/`

## Project Structure
```
/
├── FileTransfer.sln                 # Solution file
├── FileTransfer/                    # Main application directory
│   ├── FileTransfer.fsproj          # Main application project
│   ├── Program.fs                   # Application entry point
│   ├── Dependencies.fs              # Reader monad + DI abstractions
│   ├── Options.fs                   # Command line options
│   ├── FileTransfer.fs              # Core transfer logic
│   ├── Checksum.fs                  # Checksum verification
│   ├── RetryLogic.fs                # Retry mechanisms
│   ├── UserInteraction.fs           # User prompts
│   └── ProgressReporter.fs          # Progress display
├── FileTransfer.Tests/              # Test project directory
│   ├── FileTransfer.Tests.fsproj    # Test project file
│   ├── TestHelpers.fs               # Test utilities and mocks
│   ├── ChecksumTests.fs             # Checksum unit tests
│   ├── RetryLogicTests.fs           # Retry logic unit tests
│   ├── UserInteractionTests.fs      # User interaction unit tests
│   └── FileTransferTests.fs         # File transfer unit tests
├── CLAUDE.md                        # AI documentation
└── .gitignore                       # Git ignore file
```