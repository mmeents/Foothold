# replaceContent
edit

## Description
Replaces text in an item's content: a file, or the notes of any other item, such as a todo. oldText must match exactly one place, so include the lines around it if it repeats. Returns the changed lines and a new ContentHash for the next edit.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| itemId | number | Item Id to replace content for |
| oldText | string | The old text to be replaced |
| newText | string | The new text to replace with |
| expectedHash | string | The expected hash of the content, use empty string to disregard. |
