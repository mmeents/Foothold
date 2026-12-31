# addDesk
management

## Description
Makes a new desk in a work group. It starts without a role, and not enabled. Only the owner can set its DeskRole, in the app. Set the rest with updateItemProperty, such as Operator, SysPrompt and OnSuccessTo.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| workGroupId | number | Item id of the work group to put it in |
| name | string | Name of the desk |