using System.Data;
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using InnovationHubApi.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Servicios;
public class InitiativesService(InnovationHubContext db)
{
    static readonly string[] Types = ["Idea", "Necesidad", "Reto"];
    static readonly string[] Categories = ["Tecnología", "Educación", "Sostenibilidad", "Impacto social", "Negocios y emprendimiento", "Salud y bienestar", "Cultura y creatividad", "Otro"];
    static readonly string[] Visibilities = ["Pública", "Institucional", "Restringida", "Privada"];
    static ApiException Error(int status, string code, string message) => new(status, code, message);
    static int ParseId(string? text) => int.TryParse(text, out var id) && id > 0 ? id : throw Error(400,"VALIDATION_ERROR","Identificador inválido");
    static bool Text(string? s, int min, int max) => s != null && s.Trim().Length >= min && s.Trim().Length <= max;
    static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
    static PersonDto Person(User u) => new(u.Id.ToString(), string.Join(" ", new[] {u.FirstName,u.LastName,u.SecondLastName}.Where(x => !string.IsNullOrWhiteSpace(x))));
    static bool Member(Initiative i, User? u) => u != null && (i.OwnerId == u.Id || i.InitiativeMembers.Any(m => m.UserId == u.Id));
    static object Represent(Initiative i, User? user, bool summary = false)
    {
        var skills = i.Skills.OrderBy(s => s.Name).Select(s => new SkillDto(s.Id.ToString(),s.Name)).ToArray();
        if (i.Visibility == "Restringida" && !Member(i,user)) return new InitiativeRestrictedDto(i.Id.ToString(),i.Title,i.Type,i.Summary,i.Category,skills);
        if (summary) return new InitiativeSummaryDto(i.Id.ToString(),i.Title,i.Type,i.Summary,i.Category,skills,i.Visibility,i.Status,i.Capacity,i.InitiativeMembers.Count,Utc(i.CreatedAt));
        return new InitiativeDetailDto(i.Id.ToString(),i.Title,i.Type,i.Summary,i.Category,skills,i.Description,i.Problem,i.Beneficiaries,i.Capacity,i.Visibility,i.Status,Person(i.Owner),i.InitiativeMembers.OrderBy(m => m.Position).Select(m => new MemberDto(Person(m.User),m.Role,Utc(m.JoinedAt))).ToArray(),i.InitiativeTags.OrderBy(t => t.Position).Select(t => t.Value).ToArray(),i.PublishedAt is null ? null : Utc(i.PublishedAt.Value),Utc(i.CreatedAt),Utc(i.UpdatedAt));
    }
    IQueryable<Initiative> WithDetails() => db.Initiatives.AsSplitQuery().Include(i => i.Skills).Include(i => i.Owner).Include(i => i.InitiativeMembers).ThenInclude(m => m.User).Include(i => i.InitiativeTags);
    static void Pagination(int page,int size) { if (page < 1 || size < 1 || size > 100 || (long)(page-1)*size > int.MaxValue) throw Error(400,"VALIDATION_ERROR","Paginación inválida"); }
    /// <summary>Lista las iniciativas visibles o las propias, con filtros y paginación.</summary>
    /// <param name="user">Usuario autenticado, o null para un visitante.</param>
    /// <param name="type">Tipo de iniciativa que se desea filtrar.</param>
    /// <param name="category">Categoría que se desea filtrar.</param>
    /// <param name="skill">Identificador de la competencia requerida.</param>
    /// <param name="q">Texto de búsqueda en título, resumen o etiquetas.</param>
    /// <param name="page">Número de página, desde uno.</param>
    /// <param name="size">Cantidad máxima de resultados por página.</param>
    /// <param name="mine">Indica si se consultan las iniciativas del propietario.</param>
    /// <returns>Una página de iniciativas y su total.</returns>
    public async Task<PagedResponse<object>> ListAsync(User? user, string? type, string? category, string? skill, string? q, int page, int size, bool mine)
    {
        Pagination(page,size);
        if (new[]{type,category,q}.Any(x => x?.Length > 120)) throw Error(400,"VALIDATION_ERROR","Filtros inválidos");
        var query = db.Initiatives.AsQueryable();
        if (mine) query = query.Where(i => i.OwnerId == user!.Id);
        else {
            query = query.Where(i => i.Status != "Borrador" && i.Status != "Archivada" && (i.Visibility == "Pública" || (user != null && (i.Visibility == "Institucional" || i.Visibility == "Restringida"))));
            if (!string.IsNullOrEmpty(type)) query = query.Where(i => i.Type == type);
            if (!string.IsNullOrEmpty(category)) query = query.Where(i => i.Category == category);
            if (!string.IsNullOrEmpty(skill)) { var sid=ParseId(skill); query=query.Where(i => i.Skills.Any(s => s.Id == sid)); }
            if (!string.IsNullOrWhiteSpace(q)) { var term=q.Trim(); query=query.Where(i => i.Title.Contains(term) || i.Summary.Contains(term) || i.InitiativeTags.Any(t => t.Value.Contains(term))); }
        }
        var total = await query.CountAsync();
        var ids = query.OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id).Skip((page-1)*size).Take(size).Select(i => i.Id);
        var rows = await WithDetails().AsNoTracking().Where(i => ids.Contains(i.Id)).OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id).ToListAsync();
        return new(rows.Select(i => Represent(i,user,!mine)).ToArray(),page,size,total,(int)Math.Ceiling((double)total/size));
    }
    /// <summary>Consulta una iniciativa aplicando sus reglas de visibilidad.</summary>
    /// <param name="id">Identificador de la iniciativa.</param>
    /// <param name="user">Usuario autenticado, o null para un visitante.</param>
    /// <returns>El detalle o la vista restringida de la iniciativa.</returns>
    public async Task<object> GetAsync(string id, User? user)
    {
        var n=ParseId(id);
        var i=await WithDetails().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==n) ?? throw Error(404,"NOT_FOUND","Iniciativa inexistente");
        if (i.Visibility=="Privada" && !Member(i,user)) throw Error(404,"NOT_FOUND","Iniciativa inexistente");
        if (user==null && (i.Visibility=="Institucional" || i.Visibility=="Restringida")) throw Error(401,"UNAUTHENTICATED","Inicie sesión");
        return Represent(i,user);
    }
    async Task<List<Skill>> ValidateAsync(InitiativeInput d, int? existingId = null)
    {
        var tags=d.Tags ?? [];
        if (!Text(d.Title,5,80) || !Types.Contains(d.Type) || !Text(d.Summary,20,200) || !Text(d.Description,30,1000) || !Categories.Contains(d.Category) || !Visibilities.Contains(d.Visibility) || (!string.IsNullOrEmpty(d.Problem) && !Text(d.Problem,10,500)) || (!string.IsNullOrEmpty(d.Beneficiaries) && !Text(d.Beneficiaries,10,150)) || d.Capacity is < 1 or > 20 || d.SkillIds == null || d.SkillIds.Length==0 || tags.Any(t=>!Text(t,2,20)) || tags.Select(t=>t.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=tags.Length) throw Error(400,"VALIDATION_ERROR","Los datos de la iniciativa no son válidos");
        var ids=d.SkillIds.Select(ParseId).ToArray();
        if (ids.Distinct().Count()!=ids.Length) throw Error(400,"VALIDATION_ERROR","Competencias duplicadas");
        var skills=await db.Skills.Where(s=>ids.Contains(s.Id)).ToListAsync();
        if (skills.Count!=ids.Length) throw Error(404,"NOT_FOUND","Competencia inexistente");
        var key=d.Title!.Trim().ToLowerInvariant();
        if (await db.Initiatives.AnyAsync(i=>i.TitleKey==key && i.Id!=existingId)) throw Error(409,"CONFLICT","El título ya existe");
        return skills;
    }
    static void Assign(Initiative i, InitiativeInput d, List<Skill> skills)
    {
        i.Title=d.Title!.Trim(); i.TitleKey=i.Title.ToLowerInvariant(); i.Type=d.Type!; i.Summary=d.Summary!.Trim(); i.Description=d.Description!.Trim(); i.Problem=string.IsNullOrWhiteSpace(d.Problem)?null:d.Problem.Trim(); i.Beneficiaries=string.IsNullOrWhiteSpace(d.Beneficiaries)?null:d.Beneficiaries.Trim(); i.Category=d.Category!; i.Capacity=d.Capacity; i.Visibility=d.Visibility!; i.UpdatedAt=DateTime.UtcNow;
        i.Skills.Clear(); foreach(var s in skills) i.Skills.Add(s);
    }
    /// <summary>Valida y crea una iniciativa con su propietario como primer integrante.</summary>
    /// <param name="d">Datos de la iniciativa y sus competencias.</param>
    /// <param name="user">Usuario que será propietario.</param>
    /// <returns>El detalle de la iniciativa creada.</returns>
    public async Task<object> CreateAsync(InitiativeInput d, User user)
    {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var skills=await ValidateAsync(d); var now=DateTime.UtcNow;
        var i=new Initiative { OwnerId=user.Id, Owner=user, Status="Publicada", PublishedAt=now, CreatedAt=now };
        Assign(i,d,skills);
        i.InitiativeMembers.Add(new InitiativeMember {UserId=user.Id, User=user, Role="Propietario", JoinedAt=now, Position=0});
        foreach(var (tag,pos) in (d.Tags ?? []).Select((v,p)=>(v,p))) i.InitiativeTags.Add(new InitiativeTag { Position=pos, Value=tag.Trim() });
        db.Initiatives.Add(i); await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(i,user);
    }
    /// <summary>Actualiza una iniciativa editable del propietario.</summary>
    /// <param name="id">Identificador de la iniciativa.</param>
    /// <param name="d">Datos editables de la iniciativa.</param>
    /// <param name="user">Usuario que solicita el cambio.</param>
    /// <returns>El detalle de la iniciativa actualizada.</returns>
    public async Task<object> UpdateAsync(string id, InitiativeInput d, User user)
    {
        var n=ParseId(id); await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var i=await WithDetails().SingleOrDefaultAsync(x=>x.Id==n) ?? throw Error(404,"NOT_FOUND","Iniciativa inexistente");
        if(i.OwnerId!=user.Id) throw Error(403,"FORBIDDEN","Solo el propietario puede modificar la iniciativa");
        if(i.Status is "Archivada" or "Convertida en proyecto") throw Error(409,"CONFLICT","La iniciativa no se puede modificar");
        if(d.Capacity<i.InitiativeMembers.Count) throw Error(409,"CONFLICT","La capacidad es menor al equipo actual");
        var skills=await ValidateAsync(d,n); Assign(i,d,skills);
        db.InitiativeTags.RemoveRange(i.InitiativeTags); await db.SaveChangesAsync();
        i.InitiativeTags.Clear(); foreach(var (tag,pos) in (d.Tags ?? []).Select((v,p)=>(v,p))) i.InitiativeTags.Add(new InitiativeTag { InitiativeId=n, Position=pos, Value=tag.Trim() });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(i,user);
    }
    /// <summary>Elimina una iniciativa sin dependencias o la archiva si tiene información relacionada.</summary>
    /// <param name="id">Identificador de la iniciativa.</param>
    /// <param name="user">Usuario que debe ser propietario.</param>
    public async Task DeleteAsync(string id, User user)
    {
        var n=ParseId(id); await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var i=await WithDetails().Include(x=>x.Requests).Include(x=>x.Project).SingleOrDefaultAsync(x=>x.Id==n) ?? throw Error(404,"NOT_FOUND","Iniciativa inexistente");
        if(i.OwnerId!=user.Id) throw Error(403,"FORBIDDEN","Solo el propietario puede eliminar la iniciativa");
        if(i.Requests.Count>0 || i.Project!=null || i.InitiativeMembers.Any(m=>m.UserId!=i.OwnerId)) { i.Status="Archivada"; i.UpdatedAt=DateTime.UtcNow; }
        else { i.Skills.Clear(); db.InitiativeTags.RemoveRange(i.InitiativeTags); db.InitiativeMembers.RemoveRange(i.InitiativeMembers); db.Initiatives.Remove(i); }
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
}
