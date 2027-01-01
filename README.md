# Bagar.io
Real-time multiplayer game using WebSockets, with dynamic player growth.

## Installation

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

From the root of the project:

```bash
dotnet restore
```

## Run

Start the server:

```bash
dotnet run --project Server
```

Then, in another terminal, start a client (one per player):

```bash
dotnet run --project Client
```

Press Enter in the server terminal to stop it.
