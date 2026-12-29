# Change Log
### Note: General Buildout Branch
Being so means changes may evolve drastically between commits and versions. 

### Foothold 1.6.12 12/29/2026
 - ## Migration Added Update Database Required.
 - Migration version is 1.6.13 as there are 2.
 - Enhances with TestSuite types.
 - Adds runTest tool so agents can run tests.  
   - Results are reported as child TestResult types.

### Foothold 1.6.11 12/29/2026
 - No new migrations since 1.6.9 App only changes.
 - Add Drag N Drop to the app.
 - Adds EmptyDesk and Remove Completed Todo commands to App.  

### Foothold 1.6.10 12/29/2026  
 - Checked and verified was able to run all 3 lines, here they are independent. 
 - Now you need to add a desk and todo to provide tool access for them via the checkin tool.  
 - Brought over cli clients
 - More CheckIn tuning and main Lines Tab construction. 
 - Updated Readme. 	 
 - Adds first draft 6.9 ending mcp commands to defs Checkin to act as agent authentication to unlock the tools. 

### Foothold 1.6.8 12/28/2026 
 - Adds first draft 6.8 ending mcp commands to defs CompleteTodo, RejectTodo, reviewPass, reviewFail 
 
### Foothold 1.6.7 12/28/2026
 - Adds Gateway Syncs for Grok Build, LM Studio and Claude Code.
 - Starts a Main Buildout Branch to accumulate until project status moves from main first build out to later review and features.
 - Verified I was able to get the models on Lm Studio, Grok Build and Codes models are hard coded but all are listed.
 - Verified Credentials are addable, Desk Roles and Desks addable. 
 - All updates are logged as changes including app users which is wild...
 - Still need to set up the lines.
  
### Foothold 1.6.6 12/28/2026 
 - Adds update Name and Property commands to Mcp
 - Adds Name, Property, Delete, Archive, Refresh context menus to treeview in app.

### Foothold 1.6.5 12/28/2026 4am signoff.
 - Folks this thing is a beast. and operational. 
 - Two forms of logging, Mediator logging that is every request response and every change before and after.
 - logs and app refresh on timers you can sit back and wach it build in the direction you want to go.
 - Adds Search tool.  
 - since 1.6.4 added addFolder and addFile ops, new migration. 

### Foothold 1.6.3 12/28/2026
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

### Foothold 1.6.1 12/27/2026
 - Adds Mcp App with first 5 tools. (GetItem, GetItemType, ListProjects, Search, Help)
 - Reorganizes the CommandDef enum.

### Foothold 1.5.3 12/26/2026
 - Adds a new command to the app to display the current session ID and its associated human presence model ID.
 - Updates the session handler to log any discrepancies between the session ID and the human presence model ID for debugging purposes.
 - Enhances the Foothold.Tests Suite with additional test cases for the new command and session logging functionality.
 - Adds Properties Tab and the Lookup handlers
 - Works out save to disk and primary editors. 
 - Adds Settings and CommandDef to the DbContext for persistence.

### Foothold 1.5.2 12/26/2026
 - Fixes a bug where the human presence model missed a set, and now assigns its ID to the session.
 - Adds Foothold.Tests Suite to test the app session handler and other core functionalities.
 - Migration to update enum descriptions.
	
### Foothold 1.5.1 12/25/2026
 - Name changes from Agen to Foothold. 
 - Project gets a repo.  
 - App Gets watchers on projects and auto refresh of the tree to start like DaemonsMCP.

### Foothold 1.4.1 12/25/2026
Adds MachineId to Item, 
reorganizes the ItemType enum 
adds base watcher indexer handlers.

### Foothold 1.3.1 12/24/2026
Adds tree view to app and works out changes adding git and machine changes. Adds Mediator tracing. cuts more of the enum down and reorganizes filing machine specific details under machine instead of under org.

### Foothold 1.2.1 12/23/2026
Brings up initial windows forms app and works throught the Session changes.

### 12/21/2026 Foothold 1.1.0 
From the idea of creating a software house as an app. 
DaemonsMCP was the first version, WeaversGuild was the second.
Foothold is an attempt to bring the best of both worlds together to create 
a software house as an app that is agentic first oriented, and can be used 
to weave code, docs, and data together in a structured agentic manner.  V1 starts
with a library and an Api to cast the database and the journey starts.

