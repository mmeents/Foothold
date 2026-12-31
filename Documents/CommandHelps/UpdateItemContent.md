# updateItemContent
edit

## Description
Overwrites all of an item's content. For anything smaller use replaceContent, which can't lose the rest of it.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| itemId | number | Item id to overwrite the content of |
| text | string | All of the new text |
| expectedHash | string | ContentHash from getItem or the last edit. Required unless the content is empty |