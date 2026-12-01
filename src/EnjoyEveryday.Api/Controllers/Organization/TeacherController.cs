using EnjoyEveryday.Application.Services;
using EnjoyEveryday.Domain.Entities;
using EnjoyEveryday.Shared.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnjoyEveryday.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class TeacherController : ControllerBase
{
    private readonly ITeacherService _teacherService;
    private readonly ITenantContext _tenantContext;

    public TeacherController(ITeacherService teacherService, ITenantContext tenantContext)
    {
        _teacherService = teacherService;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        if (_tenantContext.TenantId == Guid.Empty) return Unauthorized();
        var teachers = await _teacherService.GetAllTeachersAsync(_tenantContext.TenantId, cancellationToken);
        return Ok(teachers);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (_tenantContext.TenantId == Guid.Empty) return Unauthorized();
        var teacher = await _teacherService.GetTeacherByIdAsync(_tenantContext.TenantId, id, cancellationToken);
        if (teacher == null) return NotFound();
        return Ok(teacher);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Teacher teacher, CancellationToken cancellationToken)
    {
        if (_tenantContext.TenantId == Guid.Empty) return Unauthorized();
        teacher.TenantId = _tenantContext.TenantId;
        var created = await _teacherService.CreateTeacherAsync(teacher, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] Teacher teacher, CancellationToken cancellationToken)
    {
        if (_tenantContext.TenantId == Guid.Empty) return Unauthorized();
        if (id != teacher.Id) return BadRequest("ID mismatch");
        teacher.TenantId = _tenantContext.TenantId;
        await _teacherService.UpdateTeacherAsync(teacher, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (_tenantContext.TenantId == Guid.Empty) return Unauthorized();
        await _teacherService.DeleteTeacherAsync(_tenantContext.TenantId, id, cancellationToken);
        return NoContent();
    }
}
