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

  // Making a survey. It starts as a draft, which is the only time that it can change, and is then opened for submissions.
  // CommandId is an ACmd, or FromApp.

  /// <param name="RefItemId">What the survey is about, which everyone who takes it gets to read. 0 for none.</param>
  public record AddSurveyCommand(int FolderId, string Name, string? Version = null, int RefItemId = 0, int CommandId = ChangeLogExt.FromApp)
    : IMcpRequest, IRequest<SurveyPartDto>;

  /// <param name="Number">Only for display. Empty takes the next one.</param>
  /// <param name="QuestionTypeId">QuestionSingleChoice or QuestionOpenEnded.</param>
  public record AddQuestionCommand(int SurveyId, string? Number, int QuestionTypeId, string Text, bool Required, int CommandId = ChangeLogExt.FromApp)
    : IMcpRequest, IRequest<SurveyPartDto>;

  /// <param name="Code">What is given as the answer. Empty takes the next letter.</param>
  /// <param name="NextQuestionId">A later question to go to instead of the next one. 0 for none.</param>
  public record AddQuestionOptionCommand(int QuestionId, string? Code, string Text, int Score = 0, int NextQuestionId = 0, bool EndsSurvey = false,
    int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<SurveyPartDto>;

  public record OpenSurveyCommand(int SurveyId, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<SurveyStatusDto>;

  /// <summary>Ends it. Submissions that aren't finished are marked abandoned, and go on if it is opened again.</summary>
  public record CloseSurveyCommand(int SurveyId, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<SurveyStatusDto>;

  /// <param name="Id">Of the survey, question or option that was added.</param>
  public record SurveyPartDto(int Id, int ParentId, string Name, string Note);

  public record SurveyStatusDto(int SurveyId, string Name, string Status, int Questions, int Submissions, int Abandoned, string Note);

  public class SurveyPartCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<AddSurveyCommand, SurveyPartDto>, IRequestHandler<AddQuestionCommand, SurveyPartDto>,
      IRequestHandler<AddQuestionOptionCommand, SurveyPartDto> {

    public async Task<SurveyPartDto> Handle(AddSurveyCommand request, CancellationToken cancellationToken) {
      var name = Needed(request.Name, "name");
      var folder = await Find(request.FolderId, cancellationToken);
      if ((AItemType)folder.ItemTypeId is not (AItemType.ProjectFolderModel or AItemType.RelativeFolderModel))
        throw new InvalidOperationException("A survey goes in a project folder or a folder inside one.");
      var about = request.RefItemId > 0 ? await Find(request.RefItemId, cancellationToken) : null;

      return await Add(folder, AItemType.SurveyModel, name, request.CommandId, survey => {
        if (!string.IsNullOrWhiteSpace(request.Version)) survey.SetProp(Cx.ItVersion, request.Version.Trim());
        if (about == null) return;
        survey.SetProp(Cx.ItReferenceItem, about.Id.ToString());
        if (survey.Properties.FirstOrDefault(p => p.Name == Cx.ItReferenceItem) is { } property) property.ReferenceItemTypeId = about.ItemTypeId;   // its editor lists these
      }, $"It is a draft. Add all of its questions with {CmdExts.CmdAddQuestion}, then their options, then use {CmdExts.CmdOpenSurvey}.", cancellationToken);
    }

    public async Task<SurveyPartDto> Handle(AddQuestionCommand request, CancellationToken cancellationToken) {
      var text = Needed(request.Text, "text");
      if ((AItemType)request.QuestionTypeId is not (AItemType.QuestionSingleChoice or AItemType.QuestionOpenEnded))
        throw new ArgumentException($"{request.QuestionTypeId} is not a question type. Use {(int)AItemType.QuestionSingleChoice} to pick one option, " +
          $"or {(int)AItemType.QuestionOpenEnded} for an open answer.");
      var survey = await Draft(request.SurveyId, cancellationToken);
      var number = request.Number?.Trim() is { Length: > 0 } given ? given
        : (await context.Items.CountAsync(i => i.ParentId == survey.Id && i.ItemTypeId == (int)AItemType.QuestionModel && !i.IsArchived, cancellationToken) + 1).ToString();

      return await Add(survey, AItemType.QuestionModel, $"{number} - {text}".AsItemName(), request.CommandId, question => {
        question.SetProp(Cx.ItNumber, number);
        question.SetProp(Cx.ItType, request.QuestionTypeId.ToString());
        question.SetProp(Cx.ItQuestion, text.AsMemo());
        question.SetProp(Cx.ItRequired, request.Required.ToString());
      }, request.QuestionTypeId == (int)AItemType.QuestionOpenEnded ? "It takes any text."
        : $"Add its options with {CmdExts.CmdAddQuestionOption}. One that branches needs the question it goes to, so add all questions first.", cancellationToken);
    }

    public async Task<SurveyPartDto> Handle(AddQuestionOptionCommand request, CancellationToken cancellationToken) {
      var text = Needed(request.Text, "text");
      var question = await context.LoadPart(request.QuestionId, AItemType.QuestionModel, cancellationToken);
      var survey = await Draft(question.ParentId ?? 0, cancellationToken);
      if (question.IsOpenEnded()) throw new InvalidOperationException($"Question {question.Label()} is open ended, so it has no options.");

      if (request.NextQuestionId != 0) {
        if (request.EndsSurvey) throw new ArgumentException("An option can go to another question or end the survey, not both.");
        var questions = await context.SurveyParts(survey.Id, AItemType.QuestionModel, cancellationToken);
        if (questions.FindIndex(q => q.Id == request.NextQuestionId) <= questions.FindIndex(q => q.Id == question.Id)) {
          var later = questions.SkipWhile(q => q.Id != question.Id).Skip(1).Select(q => $"{q.Id} ({q.Label()})").ToList();
          throw new ArgumentException($"{request.NextQuestionId} is not a later question of this survey. " +
            (later.Count == 0 ? "There is none after this one yet." : $"Those are {string.Join(", ", later)}."));
        }
      }

      var taken = (await context.SurveyParts(survey.Id, AItemType.OptionModel, cancellationToken))
        .Where(o => o.ParentId == question.Id).Select(o => o.Prop(Cx.ItCode).Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
      var code = request.Code?.Trim() ?? "";
      if (taken.Contains(code)) throw new ArgumentException($"Question {question.Label()} already has an option {code}.");
      for (var n = 0; code.Length == 0; n++) {
        var free = n < 26 ? ((char)('A' + n)).ToString() : (n + 1).ToString();
        if (!taken.Contains(free)) code = free;
      }

      return await Add(question, AItemType.OptionModel, $"{code} - {text}".AsItemName(), request.CommandId, option => {
        option.SetProp(Cx.ItCode, code);
        option.SetProp(Cx.ItOption, text.AsMemo());
        if (request.Score != 0) option.SetProp(Cx.ItScore, request.Score.ToString());
        if (request.NextQuestionId != 0) option.SetProp(Cx.ItNextQuestion, request.NextQuestionId.ToString());
        if (request.EndsSurvey) option.SetProp(Cx.ItEndsSurvey, true.ToString());
      }, $"Its code is {code}.", cancellationToken);
    }

    private async Task<SurveyPartDto> Add(Item parent, AItemType type, string name, int commandId, Action<Item> fill, string note,
        CancellationToken cancellationToken) {

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var row = await context.AddItemRow(parent.Id, parent.MachineId, type, name, cancellationToken);
      fill(row);
      context.AddChange(row.Id, session.SessionId, commandId, ChangeLogExt.Added, null, "");
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([parent.Id]), cancellationToken);
      return new SurveyPartDto(row.Id, parent.Id, row.Name, note);
    }

    private async Task<Item> Draft(int surveyId, CancellationToken cancellationToken) {
      var survey = await context.LoadPart(surveyId, AItemType.SurveyModel, cancellationToken);
      return survey.Status() == AItemType.SurveyDraftState ? survey
        : throw new InvalidOperationException($"{survey.Name} is not a draft any more. Changing it now would mix answers to different questions.");
    }

    private async Task<Item> Find(int itemId, CancellationToken cancellationToken) =>
      await context.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == itemId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {itemId} was not found.");

    private static string Needed(string? text, string what) =>
      string.IsNullOrWhiteSpace(text) ? throw new ArgumentException($"Give it a {what}.") : text.Trim();
  }

  public class SurveyStatusCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<OpenSurveyCommand, SurveyStatusDto>, IRequestHandler<CloseSurveyCommand, SurveyStatusDto> {

    public async Task<SurveyStatusDto> Handle(OpenSurveyCommand request, CancellationToken cancellationToken) {
      var questions = await context.SurveyParts(request.SurveyId, AItemType.QuestionModel, cancellationToken);
      var survey = await context.LoadPart(request.SurveyId, AItemType.SurveyModel, cancellationToken);
      var problems = questions.SurveyProblems(await context.SurveyParts(survey.Id, AItemType.OptionModel, cancellationToken));
      if (problems.Count > 0) throw new InvalidOperationException($"{survey.Name} can't be opened yet. {string.Join(" ", problems)}");
      return await SetStatus(survey.Id, AItemType.SurveyOpenState, request.CommandId, questions.Count,
        $"It takes submissions now. An agent on a todo starts one with {CmdExts.CmdAddSubmission} and id {survey.Id}.", cancellationToken);
    }

    public async Task<SurveyStatusDto> Handle(CloseSurveyCommand request, CancellationToken cancellationToken) {
      var survey = await context.LoadPart(request.SurveyId, AItemType.SurveyModel, cancellationToken);
      if (survey.Status() == AItemType.SurveyDraftState) throw new InvalidOperationException($"{survey.Name} was never opened.");
      var questions = await context.SurveyParts(survey.Id, AItemType.QuestionModel, cancellationToken);
      return await SetStatus(survey.Id, AItemType.SurveyClosedState, request.CommandId, questions.Count,
        $"{CmdExts.CmdSurveyResults} has the outcome.", cancellationToken);
    }

    private async Task<SurveyStatusDto> SetStatus(int surveyId, AItemType status, int commandId, int questions, string note, CancellationToken cancellationToken) {
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockRow(surveyId, cancellationToken);                  // or a submission could start while it closes
      context.ChangeTracker.Clear();
      var survey = await context.LoadPart(surveyId, AItemType.SurveyModel, cancellationToken);
      var submissions = await context.Items.Include(i => i.Properties)
        .Where(i => i.ParentId == surveyId && i.ItemTypeId == (int)AItemType.SubmissionModel && !i.IsArchived).ToListAsync(cancellationToken);

      void Set(Item row, AItemType to) {
        context.AddChange(row.Id, session.SessionId, commandId, Cx.ItStatus, row.Prop(Cx.ItStatus), to.AsIntString());
        row.SetProp(Cx.ItStatus, to.AsIntString());
      }
      Set(survey, status);
      if (status == AItemType.SurveyClosedState)
        foreach (var left in submissions.Where(s => s.Status() == AItemType.SubmissionInProgress)) Set(left, AItemType.SubmissionAbandoned);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);

      await publisher.Publish(new ItemsChangedNotification([surveyId]), cancellationToken);
      return new SurveyStatusDto(surveyId, survey.Name, status == AItemType.SurveyOpenState ? "Open" : "Closed", questions, submissions.Count,
        submissions.Count(s => s.Status() == AItemType.SubmissionAbandoned), note);
    }
  }
}
