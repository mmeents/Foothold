# Desks, todos and lines

[Back to the README](../README.md)

## The parts

| Part | What it says | Main properties |
|---|---|---|
| **Desk role** | Which tools may be used | `RoleCmds` |
| **Team member** | Who does the work | `Presence` (the model), `SysPrompt` |
| **Desk** | How the work is done, and where it goes next | `DeskRole`, `Operator`, `SysPrompt`, `Enabled` |
| **Todo** | What to do | `UserPrompt`, `RefItem`, `Ready` |

Work groups are folders for desks.

## Set up a desk

All of this is in the tree's right-click menu.

1. **Role:** on *DeskRoles*, choose **Add desk role...** and pick its commands in `RoleCmds`. Include at least one that closes a todo.
2. **Team member:** on *Team*, choose **Add team member...** and set `Presence` to a model. If there are no models yet, [turn on a gateway](AboutTheGateways.md) first.
3. **Desk:** on a work group, choose **Add desk...** and set `DeskRole` and `Operator`. Use `SysPrompt` for how the desk should work.
4. **Todo:** on the desk, choose **Add todo...** and write the task in `UserPrompt`. Point `RefItem` at the item it is about, if there is one.
5. Tick `Ready` on the todo when it may start.

**Duplicate...** saves most of these steps for the next one. A copied desk comes without its todos, and a copied todo starts over and is not Ready.

`SysPrompt` on a desk and `UserPrompt` on a todo are Scriban templates, so they can use values such as `{{model.todo.id}}` and `{{model.todo.name}}`. The editor has a preview.

## Letting an agent do it

A role can have the management tools: `addWorkGroup`, `addDeskRole`, `addDesk`, `addTodo`, `setTodoReady`, `addTeam` and `addTeamMember`. Some things stay yours, in the app:

- **Which tools a role has, and which role a desk has.** A new role has no tools, and a new desk has no role.
- **Starting a line.** Agents can add todos and mark them ready, but nothing runs until you start the line.

`setTodoReady` only works on a desk that is `Enabled`. A role that also has `updateItemProperty` can enable a desk itself, which is what you want for an agent that helps to set up desks. Leave that tool out for one that should only hand out work. With both, an agent can ready a todo on any desk and check in there.

## Two ways to work

**By hand, with `Enabled` off.** Give an agent in any MCP client the todo's id and ask it to check in. Lines leave this desk alone. If the role has no closing tools, the todo stays open, which makes it a standing pass for a long session.

**On a line, with `Enabled` on.** The line starts the agent for you. If the role has no closing tools, `completeTodo` and `rejectTodo` are added, or the agent could never finish.

## Check-in

`checkIn` with a todo's id returns the instructions and unlocks the role's tools. It is refused when the todo isn't Ready, is already closed, or its desk is busy with another one. Closing the todo locks the tools again.

A change to the role works from the next call.

An MCP client usually starts one server for all of its chats, so those chats share one check-in.

## Lines

The **Lines** tab has one line for each gateway on this machine. Select one to see its todos, and a todo to see the prompts it will get.

- **Start** runs the todos one at a time. When there are none it waits, and looks again every few seconds.
- **Stop** lets the agent finish its todo first.
- **Stop now** ends the agent too. Its todo is the first one next time.

Different lines run side by side. A gateway error stops only its own line.

Each run is saved below the todo as *Take 1*, *Take 2* and so on, with the prompts and the answer. If the agent ends without closing the todo, it gets another try, up to the desk's `MaxAttempts`.

### A todo doesn't show up in a line

Check that:

- the right line is selected
- the todo is `Ready` and not closed
- the desk is `Enabled`, and not busy with another todo
- the desk has an `Operator`, and that team member's `Presence` is a model of this gateway

## Where work goes next

Closing a todo makes a new one on the next desk, with the agent's note in it.

| How it was closed | Goes to | What it carries |
|---|---|---|
| `completeTodo` | `OnSuccessTo` | The note, and the item that was made, if any |
| `rejectTodo` | `OnPushbackTo` | The reason |
| `reviewPass` | `OnSuccessTo` | The original request and the review notes |
| `reviewFail` | `OnPushbackTo` | The original request and what has to change |
| Too many attempts | `OnFailTo` | The original request and why it failed |

- If the property isn't set, the new todo goes to the machine's log desk.
- The new todo is Ready when the next desk is `Enabled`. After too many attempts it never is, so that you look at it first.
- To move work between gateways, send it to a desk whose operator is on the other one.
- Nothing stops desks that send to each other in a circle. `TodoDepth` counts how many desks the work has passed through.
