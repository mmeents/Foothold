# addAnswer
survey

## Description
Answers the question that your submission is at, and returns the next one. An answer can't be changed. When Status is Finished, that was the last question.

## Parameters
| Parameter Name | Type | Description |
|---|---|---|
| submissionId | number | SubmissionId from addSubmission. |
| questionId | number | Id of the question that you answer. |
| code | string | For a choice: the code of the option. Empty for an open question |
| text | string | For an open question: your answer. For a choice it can say why |
