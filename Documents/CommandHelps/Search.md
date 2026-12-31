# search
query

## Description
Finds items by part of their name, by type, or both: files, folders, desks, todos. Total says how many matched. Call again with start = Next until it is gone. For text inside files use searchContent.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| query | string | Part of the item's name |
| byType | number | Only items of this type id, 0 means all types |
| maxResults | number | Most results to return, up to 100 |
| start | number | First match to return. Pass Next from the page before |