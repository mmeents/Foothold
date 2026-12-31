# completeTodo
todo

## Description
Closes the todo you are working on as done, and sends a new one with your note to the next desk. Call it once, when all the work is finished. Give producedItemId if you made one item that the next desk should work on.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| todoId | number | Id of the todo you are working on |
| note | string | What you did, and what the next desk needs to know |
| producedItemId | number | Item id of what you made, 0 for none |