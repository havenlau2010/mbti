using Mbti.Api.Contracts;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

[ApiController]
[Route("api/questionnaires")]
public class QuestionnairesController(MbtiDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<QuestionnaireSummaryDto>>> GetAll(CancellationToken cancellationToken)
    {
        var list = await db.Questionnaires
            .AsNoTracking()
            .OrderBy(q => q.QuestionCount)
            .Select(q => new QuestionnaireSummaryDto(
                q.Code,
                q.Title,
                q.Subtitle,
                q.Description,
                q.EstimatedMinutes,
                q.QuestionCount,
                q.IncludesJungianFunctions))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("{code}")]
    public async Task<ActionResult<QuestionnaireDetailDto>> GetByCode(string code, CancellationToken cancellationToken)
    {
        var questionnaire = await db.Questionnaires
            .AsNoTracking()
            .Include(q => q.Questions.OrderBy(x => x.OrderIndex))
            .FirstOrDefaultAsync(q => q.Code == code, cancellationToken);

        if (questionnaire is null)
        {
            return NotFound(new { message = "未找到对应题库" });
        }

        return Ok(new QuestionnaireDetailDto(
            questionnaire.Code,
            questionnaire.Title,
            questionnaire.Subtitle,
            questionnaire.Description,
            questionnaire.EstimatedMinutes,
            questionnaire.QuestionCount,
            questionnaire.IncludesJungianFunctions,
            questionnaire.Questions.Select(x => new QuestionDto(x.Id, x.OrderIndex, x.ScenarioTag, x.Prompt)).ToList()));
    }
}
