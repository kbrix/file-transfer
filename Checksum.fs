module Checksum

open System
open Options
open Dependencies

type ChecksumResult = {
    Algorithm: ChecksumAlgorithm
    Hash: string
    FilePath: string
}

let computeFileChecksum algorithm filePath = Reader (fun (deps: AppDependencies) ->
    try
        if not (deps.FileSystem.FileExists(filePath)) then
            None
        else
            let fileBytes = deps.FileSystem.ReadAllBytes(filePath)
            let hash = deps.Crypto.ComputeHash((algorithm, fileBytes))
            
            Some {
                Algorithm = algorithm
                Hash = hash
                FilePath = filePath
            }
    with
    | ex ->
        deps.Console.WriteError($"Error computing checksum for {filePath}: {ex.Message}")
        None)

let compareChecksums (checksum1: ChecksumResult) (checksum2: ChecksumResult) =
    checksum1.Algorithm = checksum2.Algorithm &&
    String.Equals(checksum1.Hash, checksum2.Hash, StringComparison.OrdinalIgnoreCase)

let getAlgorithmName algorithm =
    match algorithm with
    | ChecksumAlgorithm.MD5 -> "MD5"
    | ChecksumAlgorithm.SHA1 -> "SHA1"
    | ChecksumAlgorithm.SHA256 -> "SHA256"
    | ChecksumAlgorithm.SHA512 -> "SHA512"
    | _ -> "Unknown"