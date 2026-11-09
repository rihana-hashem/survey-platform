namespace SurveyPlatform.Domain.Surveys;

public enum SurveyStatus { Draft = 0, Active = 1, Archived = 2 }
public enum SurveyVersionStatus { Draft = 0, Published = 1 }
public enum QuestionType { Text = 0, SingleChoice = 1, MultipleChoice = 2, Rating = 3, Nps = 4 }
public enum QuestionNavigationAction { Continue = 0, GoToQuestion = 1, EndSurvey = 2 }

[Flags]
public enum InvitationChannel { Email = 1, WhatsApp = 2}
