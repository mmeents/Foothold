# Gateways

[Back to the README](../README.md)

A gateway is how Foothold reaches the models of one provider on this machine.

## Turn one on

Select **Gateways** in the tree and turn on `HasClaudeCode`, `HasLmStudio` or `HasGrok`. The gateway appears with its models below it. To list them again later, right-click the gateway and choose **Sync models**.

Turning a gateway off archives its models. Turning it on again brings the same ones back, so team members keep theirs.

| | LM Studio | Claude Code | Grok Build |
|---|---|---|---|
| **Reached through** | Its REST API | `claude` on the PATH | `grok` on the PATH |
| **Models come from** | LM Studio | A list in the code, and you can add others | `grok models` |
| **footholdmcp is set up in** | LM Studio's `mcp.json` | `.mcp.json` in the launch folder | Grok's own settings |

The server has to be named `footholdmcp` in all three.

## LM Studio

1. Start its local server and set the gateway's `UrlBase`, for example `http://localhost:1234`.
2. If the server asks for a token, set `ApiToken`. It is stored encrypted.
3. Add `footholdmcp` to LM Studio's `mcp.json`, as in the [README](../README.md#3-the-mcp-server). LM Studio also has to allow its API to use the servers in that file.
4. Sync the models.

`ContextLength` on a model is sent with every request. Set it to 0 to leave that to LM Studio.

## Claude Code

1. Install it, and log in once from a console.
2. Turn on the gateway. The first run writes `C:\ProgramData\Foothold\claude\.mcp.json`, which expects the server at `C:\Active\PublishedFoothold\FootholdMcp.exe`. If yours is somewhere else, change the path in that file. It is only written when it is missing.

To use a model that isn't listed, right-click the gateway, choose **Add Claude model...** and set its `ModelKey`.

Claude's built-in tools are turned off on a line, so it can only use Foothold's. `SkipPerms` on a model adds `--dangerously-skip-permissions`, and is on by default for new models.

## Grok Build

1. Install it, and log in once from a console.
2. Add `footholdmcp` to it with `grok mcp add`. Grok can't check in without it.
3. Turn on the gateway.

It starts in `C:\ProgramData\Foothold\grok`. Its own tools for running commands, editing files and searching the web are turned off on a line.

## When something is wrong

| What you see | Look at |
|---|---|
| "could not be started. Is it installed and on the PATH?" | Install the CLI, then restart Foothold so it sees the new PATH |
| "didn't answer in time" when syncing Grok | Run `grok models` in a console. It may be waiting for a login |
| "can't be reached" | Whether LM Studio's server is running, and `UrlBase` |
| The agent answers but never checks in | Whether `footholdmcp` is set up for that provider under exactly that name |
| The line stopped by itself | The **Last** column in the Lines tab, and the newest *Take* below the todo |
