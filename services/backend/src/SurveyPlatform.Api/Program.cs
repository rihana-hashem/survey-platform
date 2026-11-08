using SurveyPlatform.Api.Services;
using SurveyPlatform.Application.Abstractions;
using SurveyPlatform.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddInfrastructure(builder.Configuration);
var app = builder.Build();

app.Run();
