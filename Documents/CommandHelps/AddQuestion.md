# addQuestion
survey

## Description
Adds a question at the end of a draft survey. It either has options to pick one from, or takes any text. Add every question before the options, because an option can only branch to a question that exists.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| surveyId | number | Item id of the survey |
| questionTypeId | number | 71 to pick one option, 73 for an open answer |
| text | string | The question |
| optional | boolean | True when it may be skipped. Left out, it has to be answered |
| number | string | Number to show, empty for the next one |
