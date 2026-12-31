# getItem
query

## Description
Reads any item by id: a file's text, a folder's contents, a todo, and its properties. Long items come in pages. Call again with startLine = NextLine or startNode = NextNode until they are gone. ContentHash is what the edit tools take as expectedHash.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| id | number | Item id to read |
| startLine | number | First content line to return |
| startNode | number | First child node to return |
| property | string | Name of a property to read in full, when the list shows IsCut. Empty for the item itself |