# searchContent
query

## Description
Finds text inside files, and in the notes of other items, with the line numbers. Takes the text literally, as part of one line, and ignores case unless matchCase is true. Set inItemId to a project, folder, file or other item to look only there and below it, and nameContains to something like .cs. Pages by item: call again with start = Next until it is gone.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| text | string | Text to find, part of one line |
| inItemId | number | Item id of a project folder, folder, file or other item to look in and below, 0 means everywhere |
| nameContains | string | Only items with this in their name, such as .cs. Empty for all |
| matchCase | boolean | True to tell capitals from small letters |
| maxResults | number | Most items to return, up to 100 |
| start | number | First matching item to return. Pass Next from the page before |