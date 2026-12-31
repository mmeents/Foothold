# addFile
edit

## Description
Makes a new file with its text, in a project folder or a folder inside one. Never overwrites: for a file that exists use the edit tools. Returns the new item's id and the ContentHash for its first edit.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| parentId | number | Item id of the project folder or folder to put it in |
| name | string | File name with its extension, no path |
| text | string | All of the file's text |