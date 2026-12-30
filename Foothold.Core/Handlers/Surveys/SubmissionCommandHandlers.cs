using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Surveys {

  // Taking a survey, one question at a time. A submission belongs to the todo it was started for, and the tools fill in
  // the one that the agent checked in with, so nobody can answer for somebody else.

  /// <summary>Starts a submission, or goes on with the one this todo has. After a restart that gives the open question again.</summary>
  public record AddSubmissionCommand(int SurveyId, int TodoId, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<SubmissionDto>;

  /// <param name="Code">Of the option, for a choice.</param>
  /// <param name="Text">The answer to an open question. For a choice it can say why.</param>
  public record AddAnswerCommand(int SubmissionId, int QuestionId, string? Code, string? Text, int TodoId, int CommandId = ChangeLogExt.FromApp)
    : IMcpRequest, IRequest<SubmissionDto>;

  public record SkipAnswerCommand(int SubmissionId, int QuestionId, int TodoId, int CommandId = ChangeLogExt.FromApp)
    : IMcpRequest, IRequest<SubmissionDto>;

  /// <param name="Status">InProgress or Finished.</param>
  /// <param name="Passed">Questions answered or skipped. There is no total, because branches make it differ.</param>
  /// <param name="About">Only when starting or going on.</param>
  /// <param name="Question">The one to answer now. Null when finished.</param>
  public record SubmissionDto(int SubmissionId, string Status, int Passed, SurveyAboutDto? About, SurveyQuestionDto? Question, string Message);

  /// <param name="Note">Set when Content isn't all of it.</param>
  public record SurveyAboutDto(int Id, string Name, string Type, string? Content, string? Note);

  /// <param name="Type">Choice or OpenEnded.</param>
  public record SurveyQuestionDto(int Id, string Number, string Type, bool Required, string Text, IReadOnlyList<SurveyChoiceDto>? Options);

  public record SurveyChoiceDto(string Code, string Text);

  public class AddSubmissionCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<AddSubmissionCommand, SubmissionDto> {

    private const int MaxAboutChars = 16_000;      // leaves room for the question in one response

    public async Task<SubmissionDto> Handle(AddSubmissionCommand request, CancellationToken cancellationToken) {
      var addedBy = await context.OperatorOf(request.TodoId, session.Provider, cancellationToken);
      var todo = request.TodoId.ToString();

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockRow(request.SurveyId, cancellationToken);          // or two calls would start two for one todo
      var survey = await context.LoadPart(request.SurveyId, AItemType.SurveyModel, cancellationToken);
      survey.RequireOpen();
      var questions = await context.SurveyParts(survey.Id, AItemType.QuestionModel, cancellationToken);
      if (questions.Count == 0) throw new InvalidOperationException($"{survey.Name} has no questions.");

      var submission = await context.Items.Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.ParentId == survey.Id && i.ItemTypeId == (int)AItemType.SubmissionModel && !i.IsArchived
          && i.Properties.Any(p => p.Name == Cx.ItTodoItem && p.Value == todo), cancellationToken);
      if (submission == null) {
        submission = await context.AddItemRow(survey.Id, survey.MachineId, AItemType.SubmissionModel, $"{addedBy} submission", cancellationToken);
        submission.SetProp(Cx.ItSurvey, survey.Id.ToString());
        submission.SetProp(Cx.ItTodoItem, todo);
        submission.SetProp(Cx.ItAddedBy, addedBy);
        submission.SetProp(Cx.ItWaitingOn, questions[0].Id.ToString());
        context.AddChange(submission.Id, session.SessionId, request.CommandId, ChangeLogExt.Added, null, "");
      } else if (submission.Status() == AItemType.SubmissionInvalid) {
        throw new InvalidOperationException($"Submission {submission.Id} of this todo was marked invalid, so it can't go on.");
      } else if (submission.Status() == AItemType.SubmissionAbandoned) {   // the survey was closed meanwhile, and is open again
        var going = AItemType.SubmissionInProgress.AsIntString();
        context.AddChange(submission.Id, session.SessionId, request.CommandId, Cx.ItStatus, submission.Prop(Cx.ItStatus), going);
        submission.SetProp(Cx.ItStatus, going);
      }
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await mediator.Publish(new ItemsChangedNotification([survey.Id]), cancellationToken);

      if (submission.Status() == AItemType.SubmissionCompleted) return await context.NextStep(submission, null, null, cancellationToken);
      var question = questions.FirstOrDefault(q => q.Id == submission.PropInt(Cx.ItWaitingOn))
        ?? throw new InvalidOperationException($"Submission {submission.Id} waits for a question that is no longer in the survey. Only the owner can fix that, in the app.");
      return await context.NextStep(submission, question, await About(survey.PropInt(Cx.ItReferenceItem), cancellationToken), cancellationToken);
    }

    // Read with the same query as getItem, so a file that agents may not read stays out of this too.
    private async Task<SurveyAboutDto?> About(int itemId, CancellationToken cancellationToken) {
      if (itemId == 0 || await mediator.Send(new GetItemQuery(itemId), cancellationToken) is not { } page) return null;
      var content = page.Content == null ? null : PageBudget.Cut(page.Content, MaxAboutChars);
      var note = page.NextLine != null || content?.Length != page.Content?.Length ? $"This is only the start. {CmdExts.CmdGetItem} {itemId} has all of it." : page.ContentNote;
      return new SurveyAboutDto(page.Id, page.Name, page.Type, content, note);
    }
  }

  public class AnswerCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<AddAnswerCommand, SubmissionDto>, IRequestHandler<SkipAnswerCommand, SubmissionDto> {

    private sealed record Answer(Item? Option, string Text, string Label);

    public Task<SubmissionDto> Handle(AddAnswerCommand request, CancellationToken cancellationToken) =>
      Record(request.SubmissionId, request.QuestionId, request.TodoId, request.CommandId, async (survey, question) => {
        var text = request.Text?.Trim() ?? "";
        if (question.IsOpenEnded())
          return text.Length > 0 ? new Answer(null, text, text) : throw new ArgumentException($"Question {question.Label()} is open ended: give the answer as text.");

        var options = (await context.SurveyParts(survey.Id, AItemType.OptionModel, cancellationToken)).Where(o => o.ParentId == question.Id).ToList();
        var code = request.Code?.Trim() ?? "";
        var option = options.FirstOrDefault(o => code.Length > 0 && o.Prop(Cx.ItCode).Trim().Equals(code, StringComparison.OrdinalIgnoreCase))
          ?? throw new ArgumentException($"'{PageBudget.Cut(code, 100)}' is not an option of question {question.Label()}. " +
            $"Give the code of one of these: {string.Join(", ", options.Select(o => o.Prop(Cx.ItCode)))}.");
        return new Answer(option, text, option.Prop(Cx.ItCode));
      }, cancellationToken);

    public Task<SubmissionDto> Handle(SkipAnswerCommand request, CancellationToken cancellationToken) =>
      Record(request.SubmissionId, request.QuestionId, request.TodoId, request.CommandId, (_, question) =>
        question.Prop(Cx.ItRequired).AsBoolean()
          ? throw new InvalidOperationException($"Question {question.Label()} is required, so it can't be skipped.")
          : Task.FromResult(new Answer(null, "", "skipped")), cancellationToken);

    private async Task<SubmissionDto> Record(int submissionId, int questionId, int todoId, int commandId, Func<Item, Item, Task<Answer>> read,
        CancellationToken cancellationToken) {

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockRow(submissionId, cancellationToken);              // a call that is sent twice finds the next question the second time
      var submission = await context.LoadPart(submissionId, AItemType.SubmissionModel, cancellationToken);
      if (submission.PropInt(Cx.ItTodoItem) != todoId)
        throw new InvalidOperationException($"Submission {submissionId} belongs to another todo. Start your own with {CmdExts.CmdAddSubmission}.");
      var survey = await context.LoadPart(submission.ParentId ?? 0, AItemType.SurveyModel, cancellationToken);
      survey.RequireOpen();
      if (submission.Status() != AItemType.SubmissionInProgress)
        throw new InvalidOperationException(submission.Status() == AItemType.SubmissionAbandoned
          ? $"Submission {submissionId} was stopped when the survey closed. Go on with {CmdExts.CmdAddSubmission}."
          : $"Submission {submissionId} is finished.");
      var waitingOn = submission.PropInt(Cx.ItWaitingOn);
      if (waitingOn != questionId) throw new InvalidOperationException($"Submission {submissionId} is at question {waitingOn}, not {questionId}. {CmdExts.CmdAddSubmission} shows it again.");

      var questions = await context.SurveyParts(survey.Id, AItemType.QuestionModel, cancellationToken);
      var question = questions.FirstOrDefault(q => q.Id == questionId)
        ?? throw new InvalidOperationException($"Question {questionId} is no longer in the survey.");
      var answer = await read(survey, question);

      var response = await context.AddItemRow(submission.Id, submission.MachineId, AItemType.ResponseModel,
        $"Question {question.Label()}: {answer.Label}".AsItemName(), cancellationToken);
      response.SetProp(Cx.ItNumber, question.Prop(Cx.ItNumber));
      response.SetProp(Cx.ItQuestion, question.Id.ToString());
      response.SetProp(Cx.ItOption, answer.Option?.Id.ToString() ?? "");
      response.SetProp(Cx.ItResponse, answer.Text.AsMemo());
      response.SetProp(Cx.ItAddedBy, submission.Prop(Cx.ItAddedBy));
      context.AddChange(response.Id, session.SessionId, commandId, ChangeLogExt.Added, null, "");

      var next = questions.NextQuestion(question.Id, answer.Option);
      submission.SetProp(Cx.ItWaitingOn, next?.Id.ToString() ?? "0");
      if (next == null) {
        var done = AItemType.SubmissionCompleted.AsIntString();
        context.AddChange(submission.Id, session.SessionId, commandId, Cx.ItStatus, submission.Prop(Cx.ItStatus), done);
        submission.SetProp(Cx.ItStatus, done);
      }
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([survey.Id, submission.Id]), cancellationToken);
      return await context.NextStep(submission, next, null, cancellationToken);
    }
  }

  internal static class SubmissionExt {
    internal static void RequireOpen(this Item survey) {
      if (survey.Status() != AItemType.SurveyOpenState)
        throw new InvalidOperationException($"{survey.Name} is {(survey.Status() == AItemType.SurveyClosedState ? "closed" : "still a draft")}, so it takes no answers.");
    }

    /// <summary>What the agent is told after each step.</summary>
    internal static async Task<SubmissionDto> NextStep(this FootholdDb context, Item submission, Item? question, SurveyAboutDto? about,
        CancellationToken cancellationToken) {

      var passed = await context.Items.CountAsync(i => i.ParentId == submission.Id && i.ItemTypeId == (int)AItemType.ResponseModel && !i.IsArchived, cancellationToken);
      if (question == null)
        return new SubmissionDto(submission.Id, "Finished", passed, about, null, "Thank you. This survey is finished.");     // what comes next is up to the todo, which can hold more

      var options = question.IsOpenEnded() ? null : await context.Items.AsNoTracking().Include(i => i.Properties)
        .Where(i => i.ParentId == question.Id && i.ItemTypeId == (int)AItemType.OptionModel && !i.IsArchived)
        .OrderBy(i => i.Rank).ThenBy(i => i.Id).ToListAsync(cancellationToken);
      var required = question.Prop(Cx.ItRequired).AsBoolean();
      return new SubmissionDto(submission.Id, "InProgress", passed, about,
        new SurveyQuestionDto(question.Id, question.Prop(Cx.ItNumber), options == null ? "OpenEnded" : "Choice", required, question.Prop(Cx.ItQuestion),
          options?.Select(o => new SurveyChoiceDto(o.Prop(Cx.ItCode), o.Prop(Cx.ItOption))).ToList()),
        $"Answer it with {CmdExts.CmdAddAnswer}{(required ? "" : $", or pass with {CmdExts.CmdSkipAnswer}")}.");
    }
  }
}
