# Change Log
### Note: General Buildout Branch x2 - nearing completion of first build out.
Although nothing is ever finished, being so means changes will slow and stabilize. 

## Foothold 1.6.20 1/2/2026
 - Adds Find Tab to allow humans to be able to search with same tools as agents. 
 - Same filters, app gets a fast colored text boxt to show the find in a read only full source page text.
 - App only change, no database migration needed since 1.6.19. 

## Foothold 1.6.19 12/31/2026
 - ### Migration Added Update Database Required.
   - use Package Manager Console to run `Update-Database -Context FootholdDb` 
 - Adds support to the enum and tools for downstream app Kindling Pdf Specialization. 

## Foothold 1.6.18 12/31/2026
 - ### Republish Mcp is needed for new tools.
 - Updates adds missed DI registry for management tools.
 - FootholdMcp update only. 

## Foothold 1.6.17 12/31/2026
 - Adds Managment Tools to MCP so now agents can help make Workgroups and Teams.
 - Adds CommandDefs with tool defs in the Documents folder.
 - Adds Index for the tools at [Tools Index](McpToolIndex.md)
 
 
## Foothold 1.6.16 12/30/2026 
 - Adds Patterns to the app, with the tools so we can get multiple opinions.
   - Pattern: is a collection of dimensions, options and draws.
   App menu: folders get "Add pattern...". patterns get "Add dimension...", "Add option...", "Get next draw..." and "Open pattern", and dimensions get "Add option...". An open pattern gets "Close pattern...". Dimension numbers and option codes fill themselves in.
 - Adds Surveys to the app, with the tools so we can get multiple opinions.
   - Survey: is a collection of questions, options and submissions.
   App menu: folders get "Add survey...". Draft surveys get "Add choice question...", "Add open question..." and "Open survey", and choice questions get "Add option...". An open survey gets "Close survey...". Question numbers and option codes fill themselves in.

What differs from v2

 - No todo id to pass: answers go to the todo the agent checked in with, so it can't answer in someone else's submission.
 - Opening checks the survey first. It refuses a survey with no questions, a choice question with no options, duplicate codes or a bad branch, and lists what's wrong.
 - Branches only go forward. v2 allowed going back, which could loop an agent forever.
 - Reopening works. In v2, a submission abandoned at close would show its question again but refuse every answer. Now it carries on.
 - An open survey is frozen for agents. They can't change its questions or options, or anyone's answers, by setting properties. You still can in the app.
 - Results fit one response. Long answers are shortened first and counts never are. Submissions you mark invalid are left out of the counts and scores.
 - surveyResults to show survey to test takers without peers answers while it open.
	- shows all answers after it closes. so it's optional enabled by the role at the desk.

## Foothold 1.6.15 12/29/2026 🎉🎉
Adds HTML tab with viewer.
App only change, no database migration needed since 1.6.12.
![FootholdApp](https://mmeents.github.io/files/FootholdApp.png)

What the Html tab shows

|Selected	|Page|
|---|---|
|.md	|Rendered, with tables, task lists, code blocks and images from the project|
|.html	|The file itself, with its own CSS and images; shows the last saved version|
|Images	|The picture|
|Other text files	|Plain text in a code block, no syntax colouring yet|
|Todos, desks, folders and so on	|Name, type, properties (passwords as ******), notes and what's below it|
|Edits: |changes in the Content tab show up when you switch to Html, before you save.|
|Links: |a link to another project file selects it in the tree, so README → ChangeLog works. Web links open in your default browser.|

### What differs from WeaversGuild

 - Scripts are off and nothing loads from the web. Selecting a file is enough to show it, and a cloned repo can contain anything. An .html page that needs JavaScript or CDN styles will look bare.
 - Markdown is rendered in C# with Markdig, a new package in Foothold.Core.csproj. v2 loaded a script from a CDN, so this also works offline.
 - The browser starts the first time you open the tab. Its data goes in C:\ProgramData\Foothold\webview. If the WebView2 runtime is missing, you get a log line and the rest of the app carries on.

## Foothold 1.6.14 12/29/2026
In the tree menu

|Entry	|Shows on	|What it does|
|---|---|---|
|Add repo...	|Project folders and folders	|Reads the repo if one is already there; otherwise asks for an address|
|Clone	|A repo not on disk yet	|Clones into the folder, which must be empty|
|Refresh git status	|A repo on disk	|Updates the branch, last commit, change counts and branch list|
|Check out	|A branch	|Switches to it, making a local branch if it's only on the remote|

Rules to know

 - Checkout refuses while tracked files have uncommitted changes.
 - Addresses must be https:// or a local folder, with no password in them. SSH isn't supported.
 - Agents get no git tools and can't edit repo properties, because your token is sent to the address stored there.
 - Archiving a repo item leaves the repo on disk alone.

## Foothold 1.6.12 12/29/2026
 - Migration version is 1.6.13 as there are 2.
 - Enhances with TestSuite types.
 - Adds runTest tool so agents can run tests.  
   - Results are reported as child TestResult types.
	 
### How it works

 - Results: each run appears under the suite right away, then gets renamed to something like Run 3: 2 of 192 failed. Failed tests with file and line, or the build errors, come first, then the full output.
 - Logging: each run shows in both the Changes tab and the Log Viewer.
 - runTests: takes only a suite id, and returns the counts and problems directly.

## Foothold 1.6.11 12/29/2026 
 - Add Drag N Drop to the app.
 - Adds EmptyDesk and Remove Completed Todo commands to App. 
	
### What you can drag

|Item	|Onto	|Effect|
|---|---|---|
|File, folder	|Project folder or folder, including in another project	|Moves on disk and keeps its item ids|
|Project folder	|Org, or its own machine	|Moves in the tree only; its files stay put|
|Desk, work group	|Work group	|Its path, and the paths below it, follow|
|Todo	|Desk or log desk	|Changes parent|

|Menu entry	|Shows on	|Archives|
|---|---|---|
|Remove completed todos	|Desks	|Todos with status TodoCompleteForward, same as WeaversGuild|
|Empty desk...	|Desks and the stop desk	|Every todo on it, finished or not, after asking you to confirm|

## Foothold 1.6.10 12/29/2026  
 - Checked and verified was able to run all 3 lines, here they are independent. 
 - Now you need to add a desk and todo to provide tool access for them via the checkin tool.  
 - Brought over cli clients
 - More CheckIn tuning and main Lines Tab construction. 
 - Updated Readme. 	 
 - Adds first draft 6.9 ending mcp commands to defs Checkin to act as agent authentication to unlock the tools. 
	 
### What it does

One line per gateway that's on, each with its state, time, current todo and last result. Below that are the selected line's queue and what the model would be told.
Start, Stop after this one and Stop now. No line starts by itself.
**An empty line keeps waiting instead of stopping like v2's**, because another line can send it work.
A gateway error stops only that line. A todo that isn't set up is skipped for a minute.
Closing the app while a line works asks first, then stops the model. That todo is first next time.
A second Foothold on the same machine can't run the same line.

### First live run

 - In a console, run claude once and check that it's signed in.
 - Make a role "Line Test" with only getItem ticked. completeTodo and rejectTodo are added for you.
 - Make a desk "Claude Line Test": operator Opus, that role, Enabled, and OnSuccessTo set to the log desk (11).
 - Set its SysPrompt to: "You are at the {{model.desk}} desk. Do what the todo asks, then call completeTodo with your answer as the note."
 - Add a todo with this UserPrompt: "Read item 52 with getItem and say in one sentence what it tests." Tick Ready last.
 - On the Lines tab, pick the Claude line, check the preview, and press Start.

## Foothold 1.6.8 12/28/2026 
 - Adds first draft 6.8 ending mcp commands to defs CompleteTodo, RejectTodo, reviewPass, reviewFail 
 - Adds checkIn tool for agents to report in for their work. 

### How it works

 - Until check-in, everything is locked except help and checkIn.
 - A tool call knows by the todo: the server remembers only which todo checked in. Every call looks up that todo, its desk and the role. Closing the todo locks the tools again, and a role change in the app works right away.
 - Check-in needs the todo marked Ready and its desk free, so Ready is your OK. It then marks the todo in progress on that desk.
 - An agent can only close the todo it checked in with.
 - If a role has no closing tool, completeTodo and rejectTodo are added. Your Review Role needs that.
 
## Foothold 1.6.7 12/28/2026
 - Adds Gateway Syncs for Grok Build, LM Studio and Claude Code.
 - Starts a Main Buildout Branch to accumulate until project status moves from main first build out to later review and features.
 - Verified I was able to get the models on Lm Studio, Grok Build and Codes models are hard coded but all are listed.
 - Verified Credentials are addable, Desk Roles and Desks addable. 
 - All updates are logged as changes including app users which is wild...
 - Still need to set up the lines.
  
## Foothold 1.6.6 12/28/2026 
 - Adds update Name and Property commands to Mcp
 - Adds Name, Property, Delete, Archive, Refresh context menus to treeview in app.

## Foothold 1.6.5 12/28/2026 4am signoff.
 - Folks this thing is a beast. and operational. 
 - Two forms of logging, Mediator logging that is every request response and every change before and after.
 - logs and app refresh on timers you can sit back and wach it build in the direction you want to go.
 - Adds Search tool.  
 - since 1.6.4 added addFolder and addFile ops, new migration. 

## Foothold 1.6.3 12/28/2026
 - Adds a new command to the app to display the current session ID and its associated human presence model ID.
 - Updates the session handler to log any discrepancies between the session ID and the human presence model ID for debugging purposes.
 - Enhances the Foothold.Tests Suite with additional test cases for the new command and session logging functionality.
 - Adds Properties Tab and the Lookup handlers
 - Works out save to disk and primary editors. 
 - Adds Settings and CommandDef to the DbContext for persistence.
 - Adds 4 new edit commands to the app;
	- ReplaceContent
	- AppendItemContent
	- DeleteItemContentLines
	- UpdateItemContent 
 - Adds ChangeLog table to hold before and after content changes. 

## Foothold 1.6.1 12/27/2026
 - Adds Mcp App with first 5 tools. (GetItem, GetItemType, ListProjects, Search, Help)
 - Reorganizes the CommandDef enum.

## Foothold 1.5.3 12/26/2026
 - Adds a new command to the app to display the current session ID and its associated human presence model ID.
 - Updates the session handler to log any discrepancies between the session ID and the human presence model ID for debugging purposes.
 - Enhances the Foothold.Tests Suite with additional test cases for the new command and session logging functionality.
 - Adds Properties Tab and the Lookup handlers
 - Works out save to disk and primary editors. 
 - Adds Settings and CommandDef to the DbContext for persistence.

## Foothold 1.5.2 12/26/2026
 - Fixes a bug where the human presence model missed a set, and now assigns its ID to the session.
 - Adds Foothold.Tests Suite to test the app session handler and other core functionalities.
 - Migration to update enum descriptions.
	
## Foothold 1.5.1 12/25/2026
 - Name changes from Agen to Foothold. 
 - Project gets a repo.  
 - App Gets watchers on projects and auto refresh of the tree to start like DaemonsMCP.

## Foothold 1.4.1 12/25/2026
Adds MachineId to Item, 
reorganizes the ItemType enum 
adds base watcher indexer handlers.

## Foothold 1.3.1 12/24/2026
Adds tree view to app and works out changes adding git and machine changes. Adds Mediator tracing. cuts more of the enum down and reorganizes filing machine specific details under machine instead of under org.

## Foothold 1.2.1 12/23/2026
Brings up initial windows forms app and works throught the Session changes.

## 12/21/2026 Foothold 1.1.0 
From the idea of creating a software house as an app. 
DaemonsMCP was the first version, WeaversGuild was the second.
Foothold is an attempt to bring the best of both worlds together to create 
a software house as an app that is agentic first oriented, and can be used 
to weave code, docs, and data together in a structured agentic manner.  V1 starts
with a library and an Api to cast the database and the journey starts.

