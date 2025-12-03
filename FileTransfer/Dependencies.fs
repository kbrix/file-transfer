module Dependencies

open System
open System.IO
open Options

// Reader monad for dependency injection
type Reader<'Env, 'T> = Reader of ('Env -> 'T)

module Reader =
    let run (Reader f) env = f env
    
    let return' value = Reader (fun _ -> value)
    
    let bind f (Reader g) = 
        Reader (fun env -> 
            let value = g env
            let (Reader h) = f value
            h env)
    
    let map f (Reader g) =
        Reader (fun env -> f (g env))
    
    let ask = Reader (fun env -> env)
    
    let local f (Reader g) =
        Reader (fun env -> g (f env))

// File system abstraction for testability
type IFileSystem =
    abstract member FileExists: string -> bool
    abstract member DirectoryExists: string -> bool
    abstract member ReadAllBytes: string -> byte[]
    abstract member OpenFileStream: string -> Stream
    abstract member CopyFile: string * string * bool -> unit
    abstract member CreateDirectory: string -> unit
    abstract member GetFiles: string * SearchOption -> string[]
    abstract member GetFileName: string -> string
    abstract member Combine: string * string -> string
    abstract member GetDirectoryName: string -> string

// Console abstraction for testability
type IConsole =
    abstract member ReadLine: unit -> string
    abstract member Write: string -> unit
    abstract member WriteLine: string -> unit
    abstract member WriteError: string -> unit

// Crypto abstraction for testability
type ICrypto =
    abstract member ComputeHash: ChecksumAlgorithm * byte[] -> string
    abstract member ComputeHashStream: ChecksumAlgorithm * Stream -> string

// Time abstraction for testability
type ITime =
    abstract member Now: DateTime
    abstract member Sleep: int -> unit

// Application dependencies
type AppDependencies = {
    FileSystem: IFileSystem
    Console: IConsole
    Crypto: ICrypto
    Time: ITime
}

// Real implementations
type FileSystemImpl() =
    interface IFileSystem with
        member _.FileExists(path) = File.Exists(path)
        member _.DirectoryExists(path) = Directory.Exists(path)
        member _.ReadAllBytes(path) = File.ReadAllBytes(path)
        member _.OpenFileStream(path) = File.OpenRead(path) :> Stream
        member _.CopyFile(source, dest, overwrite) = File.Copy(source, dest, overwrite)
        member _.CreateDirectory(path) = Directory.CreateDirectory(path) |> ignore
        member _.GetFiles(path, searchOption) = Directory.GetFiles(path, "*", searchOption)
        member _.GetFileName(path) = Path.GetFileName(path)
        member _.Combine(path1, path2) = Path.Combine(path1, path2)
        member _.GetDirectoryName(path) = Path.GetDirectoryName(path)

type ConsoleImpl() =
    interface IConsole with
        member _.ReadLine() = Console.ReadLine()
        member _.Write(text) = Console.Write(text)
        member _.WriteLine(text) = Console.WriteLine(text)
        member _.WriteError(text) = Console.Error.WriteLine(text)

type CryptoImpl() =
    interface ICrypto with
        member _.ComputeHash(algorithm, data) =
            use hashAlgorithm =
                match algorithm with
                | ChecksumAlgorithm.MD5 -> System.Security.Cryptography.MD5.Create() :> System.Security.Cryptography.HashAlgorithm
                | ChecksumAlgorithm.SHA1 -> System.Security.Cryptography.SHA1.Create() :> System.Security.Cryptography.HashAlgorithm
                | ChecksumAlgorithm.SHA256 -> System.Security.Cryptography.SHA256.Create() :> System.Security.Cryptography.HashAlgorithm
                | ChecksumAlgorithm.SHA512 -> System.Security.Cryptography.SHA512.Create() :> System.Security.Cryptography.HashAlgorithm
                | _ -> failwith "Unsupported checksum algorithm"

            hashAlgorithm.ComputeHash(data: byte[])
            |> Array.map (fun b -> $"{b:x2}")
            |> String.concat ""

        member _.ComputeHashStream(algorithm, stream) =
            use hashAlgorithm =
                match algorithm with
                | ChecksumAlgorithm.MD5 -> System.Security.Cryptography.MD5.Create() :> System.Security.Cryptography.HashAlgorithm
                | ChecksumAlgorithm.SHA1 -> System.Security.Cryptography.SHA1.Create() :> System.Security.Cryptography.HashAlgorithm
                | ChecksumAlgorithm.SHA256 -> System.Security.Cryptography.SHA256.Create() :> System.Security.Cryptography.HashAlgorithm
                | ChecksumAlgorithm.SHA512 -> System.Security.Cryptography.SHA512.Create() :> System.Security.Cryptography.HashAlgorithm
                | _ -> failwith "Unsupported checksum algorithm"

            let bufferSize = 65536 // 64KB buffer
            let buffer = Array.zeroCreate<byte> bufferSize

            let rec readChunks () =
                let bytesRead = stream.Read(buffer, 0, bufferSize)
                if bytesRead > 0 then
                    // Use TransformBlock for current chunk
                    hashAlgorithm.TransformBlock(buffer, 0, bytesRead, buffer, 0) |> ignore
                    // Continue reading
                    readChunks()

            readChunks()
            // Finalize the hash computation
            hashAlgorithm.TransformFinalBlock(buffer, 0, 0) |> ignore

            hashAlgorithm.Hash
            |> Array.map (fun b -> $"{b:x2}")
            |> String.concat ""

type TimeImpl() =
    interface ITime with
        member _.Now = DateTime.Now
        member _.Sleep(ms) = System.Threading.Thread.Sleep(ms)

// Default production dependencies
let createProductionDependencies () = {
    FileSystem = FileSystemImpl() :> IFileSystem
    Console = ConsoleImpl() :> IConsole
    Crypto = CryptoImpl() :> ICrypto
    Time = TimeImpl() :> ITime
}