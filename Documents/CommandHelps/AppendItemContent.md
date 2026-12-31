# appendItemContent
edit

## Description
Adds lines to the end of an item's content: a file, or the notes of any other item. Returns a new ContentHash for the next edit.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| itemId | number | Item id to add to |
| text | string | Lines to add after the last one |
| expectedHash | string | ContentHash from getItem or the last edit. Empty skips the check |