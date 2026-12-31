![foothold](https://mmeents.github.io/files/FootholdRa2.png) 
# Foothold

**A foothold is a machine from the agent's perspective.** Foothold is a set of MCP and app tools for making software better and faster: a Windows app where you run the work, and an MCP server that gives agents your code, docs and todos.

It is the third version of the idea. DaemonsMCP tracked the files in projects, and WeaversGuild added desks, todos and gateways. Foothold keeps the best of both and drops the rest.

> **Status: first build up.** See the [ChangeLog](ChangeLog.md) for what is new.

## What it does

- **Tracks your projects.** Add a project folder and its files appear in the tree. The app watches the folder and follows changes on disk.
- **Gives agents small, safe edits.** They can read, search and edit files by item id, a few lines at a time. A hash check refuses edits to text that has changed since it was read.
- **Locks the tools until check-in.** An agent gets tools by checking in with a todo you gave it, and only the tools of that desk's role.
- **Logs everything.** Every edit made with the tools or in the app is kept with its before and after, so you can see who changed what. Tool calls are logged too.
- **Runs the work.** A line works through one gateway's todos. Lines for Claude Code, Grok Build and LM Studio can run side by side and send work to each other.

## Projects in the solution

| Project | What it is |
|---|---|
| `FootholdApp` | The Windows Forms app: tree, editors, Changes, Log Viewer and Lines |
| `FootholdMcp` | The MCP server that agents connect to (stdio) |
| `Foothold.Core` | Database, handlers, gateways and tools. The others share it |
| `Foothold.Api` | A small web API with Swagger |
| `Foothold.Tests` | Tests that run against a real SQL Server database |

## You need

- Windows and the .NET 10 SDK
- SQL Server (Express or Developer edition is fine)
- At least one of these to run agents: [LM Studio](https://lmstudio.ai), Claude Code or Grok Build

## Setup

### 1. Database

Set `DefaultConnection` in the `appsettings.json` of `FootholdApp`, `FootholdMcp` and `Foothold.Api`. All three must point to the same database.

Then, in Visual Studio's Package Manager Console, with `Foothold.Core` as the default project and `FootholdApp` as the startup project:

```powershell
Update-Database -Context FootholdDb
```

This creates the database. Run it again whenever you pull a version with new migrations.

### 2. The app

Set `FootholdApp` as the startup project and run it. The first start creates the organization, this machine and its folders. Right-click the machine and choose **Add project folder...** to add your code.

### 3. The MCP server

Publish `FootholdMcp`, then add it to your MCP client. Name it `footholdmcp`, because the gateways look for that name:

```json
{
  "mcpServers": {
    "footholdmcp": {
      "command": "C:\\Active\\PublishedFoothold\\FootholdMcp.exe",
      "args": ["--provider", "LmStudio"]
    }
  }
}
```

`--provider` is the name this client gets in the logs, so give each client its own.

MCP clients keep the server running. Close them before you publish a new version, or the files will be in use.

### 4. Your first desk

An agent can't do anything until it has a todo on a desk. [Desks, todos and lines](Documents/AboutDesksAndLines.md) shows how to set one up, and [Gateways](Documents/AboutTheGateways.md) covers what each kind of agent needs.

## The tools

Only `help` and `checkIn` work before check-in. The others depend on the desk's role.

| Group | Tools |
|---|---|
| Find and read | `listProjects`, `search`, `searchContent`, `getItem`, `getItemTypes`, `help` |
| Edit | `replaceContent`, `appendItemContent`, `deleteItemContentLines`, `updateItemContent`, `updateItemName`, `updateItemProperty`, `addFile`, `addFolder` |
| Todos | `checkIn`, `completeTodo`, `rejectTodo`, `reviewPass`, `reviewFail` |
| Management | `addWorkGroup`, `addDeskRole`, `addDesk`, `addTodo`, `setTodoReady`, `addTeam`, `addTeamMember` |
| Test | `runTests` |
| Make surveys | `addSurvey`, `addQuestion`, `addQuestionOption`, `openSurvey`, `closeSurvey`, `surveyResults` |
| Take surveys | `addSubmission`, `addAnswer`, `skipAnswer` |
| Patterns | `addPattern`, `addPatDimension`, `addPatDimOption`, `getNextDraw`, `acceptDraw`, `rejectDraw` |

Archiving, deleting, moving, duplicating, everything with git, and adding projects or test suites can only be done in the app. There is no tool for them.
See also [Tools Index](McpToolIndex.md)

## Good to know

- **Check-in keeps agents on task. It is not a security wall.** An agent with other ways into the machine, such as its own shell, can still use those.
- **Back up `C:\ProgramData\Foothold\keys`.** API tokens and passwords in the database are encrypted with the keys in that folder, and can't be read without them. Logs are in `logs` beside it.
- **The tests drop their database** at the start of every run. They refuse to run unless its name starts with `FootholdTest`. The connection string is in `Foothold.Tests/appsettings.json`.

## License

[MIT](LICENSE)
