using StudentContingent.API.Models;
using Microsoft.AspNetCore.Mvc;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Repository;

namespace StudentContingent.API.Controllers;

// общий CRUD для справочников, ниже три контроллера-наследника
[ApiController]
public abstract class ReferenceController<T, TRequest> : ControllerBase
    where T : class, IEntity
    where TRequest : IEntityRequest<T>
{
    private readonly ReferenceRepository<T> _repository;

    protected ReferenceController(ReferenceRepository<T> repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<List<T>>> GetAll()
    {
        return await _repository.GetAllAsync();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<T>> GetById(Guid id)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null)
        {
            return NotFound();
        }
        return entity;
    }

    [HttpPost]
    public async Task<ActionResult<T>> Create(TRequest request)
    {
        var entity = request.ToEntity();
        await _repository.AddAsync(entity);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, TRequest request)
    {
        var entity = request.ToEntity();
        if (id != entity.Id)
        {
            return BadRequest("Id в адресе и в теле запроса не совпадают.");
        }
        return await _repository.UpdateAsync(entity) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        return await _repository.DeleteAsync(id) ? NoContent() : NotFound();
    }
}

[Route("api/departments")]
public class DepartmentsController : ReferenceController<Department, DepartmentWriteRequest>
{
    public DepartmentsController(ReferenceRepository<Department> repository) : base(repository)
    {
    }
}

[Route("api/programs")]
public class StudyProgramsController : ReferenceController<StudyProgram, ProgramWriteRequest>
{
    public StudyProgramsController(ReferenceRepository<StudyProgram> repository) : base(repository)
    {
    }
}

[Route("api/benefits")]
public class BenefitCategoriesController : ReferenceController<BenefitCategory, BenefitWriteRequest>
{
    public BenefitCategoriesController(ReferenceRepository<BenefitCategory> repository) : base(repository)
    {
    }
}
