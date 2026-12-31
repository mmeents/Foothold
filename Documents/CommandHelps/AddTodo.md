# addTodo
management

## Description
Puts a new todo on a desk. It can't be started until it is marked ready, with setTodoReady or by the owner. To find the desks use search with byType 1245.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| deskId | number | Item id of the desk that should do it |
| name | string | Short name of the todo |
| prompt | string | What to do, as plain text. Whoever does it knows only this and refItemId, so say all that it takes |
| refItemId | number | Item id of what it is about, 0 for none |