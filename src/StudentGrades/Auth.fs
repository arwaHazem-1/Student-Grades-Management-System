/// Authentication: maps usernames / passwords to roles.
/// Passwords are stored as SHA-256 hashes, never as plain text.
module StudentGrades.Auth

open System
open System.Security.Cryptography
open System.Text
open StudentGrades.Domain

type private Account =
    { Username: string
      PasswordHash: string
      Role: Role }

let hash (text: string) =
    SHA256.HashData(Encoding.UTF8.GetBytes text) |> Convert.ToHexString

let private accounts =
    [ { Username = "admin"; PasswordHash = hash "admin123"; Role = Admin }
      { Username = "viewer"; PasswordHash = hash "viewer123"; Role = Viewer } ]

/// Returns the session for valid credentials, or an error message.
let login (username: string) (password: string) : Result<Session, string> =
    let username = username.Trim().ToLowerInvariant()

    if String.IsNullOrWhiteSpace username || String.IsNullOrEmpty password then
        Error "Please enter both username and password."
    else
        accounts
        |> List.tryFind (fun a -> a.Username = username && a.PasswordHash = hash password)
        |> function
            | Some a -> Ok { Username = a.Username; Role = a.Role }
            | None -> Error "Invalid username or password."

/// Guest access with the read-only Viewer role.
let guest = { Username = "guest"; Role = Viewer } 

// h
