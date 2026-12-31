# updateItemProperty
edit

## Description
Sets one of an item's properties, by the name getItem lists it under. Where the value comes from a list, such as a todo's Status, give the id. A wrong one is refused with the choices. Passwords can't be set.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| itemId | number | Item id that has the property |
| property | string | The property's name |
| value | string | The new value. Empty clears it |