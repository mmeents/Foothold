# addQuestionOption
survey

## Description
Adds an option to a choice question of a draft survey. Picking it leads to the next question, unless it names a later one or ends the survey.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| questionId | number | Item id of the question |
| text | string | What the option says |
| code | string | Short code that is given as the answer, empty for the next letter |
| score | number | Points for picking it |
| nextQuestionId | number | Item id of a later question to go to instead of the next one, 0 for none |
| endsSurvey | boolean | True when picking it ends the survey |
