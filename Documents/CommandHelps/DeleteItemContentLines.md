# deleteItemContentLines
edit

## Description
Deletes lines startLine to endLine from an item's content, both included. Line numbers move with every edit, so read them again first if anything changed. Returns the lines around the gap and a new ContentHash.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| itemId | number | Item id to delete lines from |
| startLine | number | First line to delete |
| endLine | number | Last line to delete. 0 deletes only startLine |
| expectedHash | string | ContentHash from getItem or the last edit. Required |
