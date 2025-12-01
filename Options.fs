module Options

open CommandLine

type ChecksumAlgorithm =
    | MD5 = 0
    | SHA1 = 1
    | SHA256 = 2
    | SHA512 = 3

type OverwriteMode =
    | Prompt = 0
    | Skip = 1
    | Overwrite = 2
    | AllPrompt = 3
    | AllSkip = 4
    | AllOverwrite = 5

[<Verb("transfer", HelpText = "Transfer files with checksum verification")>]
type Options = {
    [<Option('s', "source", Required = true, HelpText = "Source file or directory path")>]
    Source: string

    [<Option('d', "destination", Required = true, HelpText = "Destination directory path")>]
    Destination: string

    [<Option('r', "recursive", Required = false, Default = false, HelpText = "Process directories recursively")>]
    Recursive: bool

    [<Option('c', "checksum", Required = false, Default = ChecksumAlgorithm.SHA256, HelpText = "Checksum algorithm: md5, sha1, sha256, sha512 (default: sha256)")>]
    ChecksumAlgorithm: ChecksumAlgorithm

    [<Option('v', "verbose", Required = false, Default = false, HelpText = "Enable verbose output")>]
    Verbose: bool

    [<Option('q', "quiet", Required = false, Default = false, HelpText = "Enable quiet mode (minimal output)")>]
    Quiet: bool

    [<Option("dry", Required = false, Default = false, HelpText = "Perform a dry run without actually copying files")>]
    DryRun: bool

    [<Option("retry-delay", Required = false, Default = 200, HelpText = "Delay between retries in milliseconds (default: 200)")>]
    RetryDelay: int

    [<Option('o', "overwrite", Required = false, Default = OverwriteMode.Prompt, HelpText = "File overwrite mode: prompt, skip, overwrite, all-prompt, all-skip, all-overwrite (default: prompt)")>]
    OverwriteMode: OverwriteMode
}